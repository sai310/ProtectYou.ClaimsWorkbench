using ProtectYou.Claims.Application.Abstractions;
using ProtectYou.Claims.Application.Contracts;
using ProtectYou.Claims.Domain.Activity;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.Documents;
using ProtectYou.Claims.Domain.Notes;

namespace ProtectYou.Claims.Application.Services;

public sealed class ClaimsQueryService(IClaimsReadRepository repository) : IClaimsQueryService
{
    public Task<PagedResult<ClaimListItemDto>> SearchAsync(ClaimSearchQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.Page < 1 || query.PageSize is < 1 or > 100
            || (long)(query.Page - 1) * query.PageSize > int.MaxValue)
        {
            throw new ApplicationValidationException("Page must be at least 1 and page size must be between 1 and 100.");
        }
        if (query.Status is { } status && !Enum.IsDefined(status))
            throw new ApplicationValidationException("The claim status filter is not supported.");
        if (query.Type is { } type && !Enum.IsDefined(type))
            throw new ApplicationValidationException("The claim type filter is not supported.");

        return repository.SearchAsync(query, cancellationToken);
    }

    public async Task<ClaimDetailDto> GetDetailAsync(Guid claimId, CancellationToken cancellationToken = default) =>
        await repository.GetDetailAsync(RequireId(claimId), cancellationToken)
        ?? throw new ApplicationNotFoundException("Claim", claimId);

    internal static Guid RequireId(Guid id)
    {
        if (id == Guid.Empty) throw new ApplicationValidationException("A non-empty ID is required.");
        return id;
    }
}

public sealed class DashboardService(IClaimsReadRepository repository) : IDashboardService
{
    public Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default) =>
        repository.GetDashboardAsync(cancellationToken);
}

public sealed class ClaimStatusService(IClaimRepository claims, IClaimsQueryService queries) : IClaimStatusService
{
    public async Task<ClaimDetailDto> UpdateStatusAsync(
        Guid claimId,
        UpdateClaimStatusRequest request,
        string actorDisplayName,
        CancellationToken cancellationToken = default)
    {
        ClaimsQueryService.RequireId(claimId);
        ArgumentNullException.ThrowIfNull(request);
        if (request.Version < 0) throw new ApplicationValidationException("Claim version cannot be negative.");
        if (string.IsNullOrWhiteSpace(actorDisplayName)) throw new ApplicationValidationException("An actor display name is required.");

        var claim = await claims.FindTrackedAsync(claimId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Claim", claimId);
        if (claim.Version != request.Version)
        {
            throw new ApplicationConflictException("The claim was changed by another request. Reload it and try again.");
        }

        var previousStatus = claim.Status;
        try
        {
            claim.TransitionTo(request.Status);
        }
        catch (ClaimStatusTransitionException exception)
        {
            throw new ApplicationConflictException(exception.Message);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new ApplicationValidationException(exception.Message);
        }

        claims.Add(new ClaimActivity(Guid.NewGuid(), claimId, ClaimActivityType.StatusChanged,
            $"Status changed from {previousStatus} to {claim.Status}.", actorDisplayName.Trim(), DateTimeOffset.UtcNow));
        try
        {
            await claims.SaveChangesAsync(cancellationToken);
        }
        catch (ApplicationConcurrencyException exception)
        {
            throw new ApplicationConflictException("The claim was changed by another request. Reload it and try again.", exception);
        }

        return await queries.GetDetailAsync(claimId, cancellationToken);
    }
}

public sealed class ClaimNotesActivityService(IClaimRepository claims, IClaimsReadRepository reads) : IClaimNotesActivityService
{
    public async Task<ClaimNoteDto> AddNoteAsync(Guid claimId, AddClaimNoteRequest request, string authorDisplayName, CancellationToken cancellationToken = default)
    {
        ClaimsQueryService.RequireId(claimId);
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Body)) throw new ApplicationValidationException("A note body is required.");
        if (string.IsNullOrWhiteSpace(authorDisplayName)) throw new ApplicationValidationException("An author display name is required.");
        if (await claims.FindTrackedAsync(claimId, cancellationToken) is null) throw new ApplicationNotFoundException("Claim", claimId);

        var now = DateTimeOffset.UtcNow;
        var note = new ClaimNote(Guid.NewGuid(), claimId, request.Body, authorDisplayName, now);
        claims.Add(note);
        claims.Add(new ClaimActivity(Guid.NewGuid(), claimId, ClaimActivityType.NoteAdded, "Claim note added.", authorDisplayName.Trim(), now));
        await claims.SaveChangesAsync(cancellationToken);
        return new ClaimNoteDto(note.Id, note.ClaimId, note.Body, note.AuthorDisplayName, note.CreatedAt);
    }

    public async Task<IReadOnlyList<ClaimActivityDto>> GetActivityAsync(Guid claimId, CancellationToken cancellationToken = default)
    {
        ClaimsQueryService.RequireId(claimId);
        return await reads.GetActivityAsync(claimId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Claim", claimId);
    }
}

public sealed class ClaimDocumentsService(
    IClaimRepository claims,
    IClaimsReadRepository reads,
    IClaimDocumentStorage storage) : IClaimDocumentsService
{
    public async Task<ClaimDocumentDto> UploadAsync(
        Guid claimId,
        UploadClaimDocumentRequest request,
        Stream content,
        string actorDisplayName,
        CancellationToken cancellationToken = default)
    {
        ClaimsQueryService.RequireId(claimId);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(content);
        if (string.IsNullOrWhiteSpace(request.OriginalFilename)) throw new ApplicationValidationException("A filename is required.");
        if (string.IsNullOrWhiteSpace(request.ContentType)) throw new ApplicationValidationException("A content type is required.");
        if (string.IsNullOrWhiteSpace(actorDisplayName)) throw new ApplicationValidationException("An actor display name is required.");
        if (request.SizeBytes < 0 || request.SizeBytes > ClaimDocument.MaximumSizeBytes)
            throw new ApplicationPayloadTooLargeException($"A document must not exceed {ClaimDocument.MaximumSizeBytes} bytes.");
        if (await claims.FindTrackedAsync(claimId, cancellationToken) is null) throw new ApplicationNotFoundException("Claim", claimId);

        var id = Guid.NewGuid();
        var storageKey = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var metadata = new ClaimDocument(id, claimId, request.OriginalFilename, request.ContentType,
            request.SizeBytes, storageKey, now);

        await storage.WriteAsync(storageKey, content, request.SizeBytes, cancellationToken);
        claims.Add(metadata);
        claims.Add(new ClaimActivity(Guid.NewGuid(), claimId, ClaimActivityType.DocumentAdded,
            $"Document added: {metadata.OriginalFilename}.", actorDisplayName.Trim(), now));
        try
        {
            await claims.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await storage.DeleteAsync(storageKey, CancellationToken.None);
            throw;
        }

        return new ClaimDocumentDto(metadata.Id, metadata.ClaimId, metadata.OriginalFilename,
            metadata.ContentType, metadata.SizeBytes, metadata.CreatedAt);
    }

    public async Task<StoredClaimDocument> DownloadAsync(Guid claimId, Guid documentId, CancellationToken cancellationToken = default)
    {
        ClaimsQueryService.RequireId(claimId);
        ClaimsQueryService.RequireId(documentId);
        var metadata = await reads.GetDocumentMetadataAsync(claimId, documentId, cancellationToken)
            ?? throw new ApplicationNotFoundException("Claim document", documentId);
        var document = await storage.OpenReadAsync(await GetStorageKeyAsync(claimId, documentId, cancellationToken), cancellationToken);
        if (document is null) throw new DocumentStorageException("The document file is missing from local storage.");
        return new StoredClaimDocument(metadata, document);
    }

    private async Task<Guid> GetStorageKeyAsync(Guid claimId, Guid documentId, CancellationToken cancellationToken)
    {
        var document = await claims.FindDocumentAsync(claimId, documentId, cancellationToken);
        return document?.StorageKey ?? throw new ApplicationNotFoundException("Claim document", documentId);
    }
}
