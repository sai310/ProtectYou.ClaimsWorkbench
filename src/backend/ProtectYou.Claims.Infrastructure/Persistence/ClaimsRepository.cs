using Microsoft.EntityFrameworkCore;
using ProtectYou.Claims.Application.Abstractions;
using ProtectYou.Claims.Application.Contracts;
using ProtectYou.Claims.Domain.Activity;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.Documents;
using ProtectYou.Claims.Domain.Notes;

namespace ProtectYou.Claims.Infrastructure.Persistence;

public sealed class ClaimsRepository(ClaimsDbContext db) : IClaimRepository, IClaimsReadRepository
{
    public async Task<Claim?> FindTrackedAsync(Guid claimId, CancellationToken cancellationToken) =>
        await db.Claims.SingleOrDefaultAsync(x => x.Id == claimId, cancellationToken);

    public async Task<ClaimDocument?> FindDocumentAsync(Guid claimId, Guid documentId, CancellationToken cancellationToken) =>
        await db.ClaimDocuments.SingleOrDefaultAsync(x => x.Id == documentId && x.ClaimId == claimId, cancellationToken);

    public void Add(ClaimNote note) => db.ClaimNotes.Add(note);
    public void Add(ClaimActivity activity) => db.ClaimActivities.Add(activity);
    public void Add(ClaimDocument document) => db.ClaimDocuments.Add(document);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ApplicationConcurrencyException("The claim changed during this update.", exception);
        }
    }

    public async Task<PagedResult<ClaimListItemDto>> SearchAsync(ClaimSearchQuery query, CancellationToken cancellationToken)
    {
        var claims = from claim in db.Claims.AsNoTracking()
                     join claimant in db.Claimants.AsNoTracking() on claim.ClaimantId equals claimant.Id
                     select new { claim, claimant };
        if (query.Status is not null) claims = claims.Where(x => x.claim.Status == query.Status);
        if (query.Type is not null) claims = claims.Where(x => x.claim.Type == query.Type);
        if (!string.IsNullOrWhiteSpace(query.Query))
        {
            var term = query.Query.Trim().Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);
            var pattern = $"%{term}%";
            claims = claims.Where(x => EF.Functions.Like(x.claim.ClaimReference, pattern, "\\")
                || EF.Functions.Like(x.claim.Summary, pattern, "\\")
                || EF.Functions.Like(x.claimant.FullName, pattern, "\\"));
        }

        var total = await claims.CountAsync(cancellationToken);
        var rows = await claims.OrderByDescending(x => x.claim.ReportedAt)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(x => new ClaimListItemDto(x.claim.Id, x.claim.ClaimReference, x.claim.Type,
                x.claim.Status, x.claimant.FullName, x.claim.ReportedAt,
                x.claim.OutstandingLiability.Amount, x.claim.OutstandingLiability.Currency.Value, x.claim.Version))
            .ToListAsync(cancellationToken);
        return new PagedResult<ClaimListItemDto>(rows, query.Page, query.PageSize, total);
    }

    public async Task<ClaimDetailDto?> GetDetailAsync(Guid claimId, CancellationToken cancellationToken)
    {
        var claim = await db.Claims.AsNoTracking().SingleOrDefaultAsync(x => x.Id == claimId, cancellationToken);
        if (claim is null) return null;
        var claimant = await db.Claimants.AsNoTracking().SingleAsync(x => x.Id == claim.ClaimantId, cancellationToken);
        var policy = claim.PolicyId is null ? null : await db.Policies.AsNoTracking()
            .Where(x => x.Id == claim.PolicyId).Select(x => new PolicyDto(x.Id, x.PolicyReference)).SingleOrDefaultAsync(cancellationToken);
        var notes = await db.ClaimNotes.AsNoTracking().Where(x => x.ClaimId == claimId).OrderBy(x => x.CreatedAt)
            .Select(x => new ClaimNoteDto(x.Id, x.ClaimId, x.Body, x.AuthorDisplayName, x.CreatedAt)).ToListAsync(cancellationToken);
        var activity = await db.ClaimActivities.AsNoTracking().Where(x => x.ClaimId == claimId).OrderByDescending(x => x.OccurredAt)
            .Select(x => new ClaimActivityDto(x.Id, x.ClaimId, x.Type, x.Summary, x.ActorDisplayName, x.OccurredAt)).ToListAsync(cancellationToken);
        var documents = await db.ClaimDocuments.AsNoTracking().Where(x => x.ClaimId == claimId).OrderByDescending(x => x.CreatedAt)
            .Select(x => new ClaimDocumentDto(x.Id, x.ClaimId, x.OriginalFilename, x.ContentType, x.SizeBytes, x.CreatedAt)).ToListAsync(cancellationToken);
        return new ClaimDetailDto(claim.Id, claim.ClaimReference, claim.Type, claim.Status, claim.Summary,
            claim.ReportedAt, claim.AssignedAdjuster,
            new ClaimantDto(claimant.Id, claimant.FullName, claimant.Email, claimant.Phone), policy,
            claim.OutstandingLiability.Amount, claim.OutstandingLiability.Currency.Value, claim.Version,
            notes, activity, documents);
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken)
    {
        var counts = await db.Claims.AsNoTracking().GroupBy(x => x.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() }).ToListAsync(cancellationToken);
        // Materialize only amount/code pairs before grouping; no values from different currencies are combined.
        var exposures = await db.Claims.AsNoTracking()
            .Select(x => new { x.OutstandingLiability.Amount, CurrencyCode = x.OutstandingLiability.Currency.Value })
            .ToListAsync(cancellationToken);
        var grouped = exposures.GroupBy(x => x.CurrencyCode, StringComparer.Ordinal)
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(group => new ExposureByCurrencyDto(group.Key, group.Sum(x => x.Amount))).ToList();
        return new DashboardDto(
            counts.SingleOrDefault(x => x.Status == ClaimStatus.Open)?.Count ?? 0,
            counts.SingleOrDefault(x => x.Status == ClaimStatus.InReview)?.Count ?? 0,
            counts.SingleOrDefault(x => x.Status == ClaimStatus.Closed)?.Count ?? 0,
            grouped);
    }

    public async Task<IReadOnlyList<ClaimActivityDto>?> GetActivityAsync(Guid claimId, CancellationToken cancellationToken)
    {
        if (!await db.Claims.AsNoTracking().AnyAsync(x => x.Id == claimId, cancellationToken)) return null;
        return await db.ClaimActivities.AsNoTracking().Where(x => x.ClaimId == claimId).OrderByDescending(x => x.OccurredAt)
            .Select(x => new ClaimActivityDto(x.Id, x.ClaimId, x.Type, x.Summary, x.ActorDisplayName, x.OccurredAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<ClaimDocumentDto?> GetDocumentMetadataAsync(Guid claimId, Guid documentId, CancellationToken cancellationToken) =>
        await db.ClaimDocuments.AsNoTracking().Where(x => x.ClaimId == claimId && x.Id == documentId)
            .Select(x => new ClaimDocumentDto(x.Id, x.ClaimId, x.OriginalFilename, x.ContentType, x.SizeBytes, x.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
}
