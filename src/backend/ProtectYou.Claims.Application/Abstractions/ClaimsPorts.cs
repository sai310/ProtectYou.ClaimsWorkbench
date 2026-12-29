using ProtectYou.Claims.Application.Contracts;
using ProtectYou.Claims.Domain.Activity;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.Documents;
using ProtectYou.Claims.Domain.Notes;

namespace ProtectYou.Claims.Application.Abstractions;

/// <summary>Read operations shaped for the claims workbench use cases.</summary>
public interface IClaimsReadRepository
{
    Task<PagedResult<ClaimListItemDto>> SearchAsync(ClaimSearchQuery query, CancellationToken cancellationToken);
    Task<ClaimDetailDto?> GetDetailAsync(Guid claimId, CancellationToken cancellationToken);
    Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<ClaimActivityDto>?> GetActivityAsync(Guid claimId, CancellationToken cancellationToken);
    Task<ClaimDocumentDto?> GetDocumentMetadataAsync(Guid claimId, Guid documentId, CancellationToken cancellationToken);
}

/// <summary>Claim write repository; SaveChangesAsync is the transaction boundary.</summary>
public interface IClaimRepository
{
    Task<Claim?> FindTrackedAsync(Guid claimId, CancellationToken cancellationToken);
    Task<ClaimDocument?> FindDocumentAsync(Guid claimId, Guid documentId, CancellationToken cancellationToken);
    void Add(ClaimNote note);
    void Add(ClaimActivity activity);
    void Add(ClaimDocument document);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IClaimDocumentStorage
{
    Task WriteAsync(Guid storageKey, Stream content, long expectedSizeBytes, CancellationToken cancellationToken);
    Task<Stream?> OpenReadAsync(Guid storageKey, CancellationToken cancellationToken);
    Task DeleteAsync(Guid storageKey, CancellationToken cancellationToken);
}

public interface IClaimsQueryService
{
    Task<PagedResult<ClaimListItemDto>> SearchAsync(ClaimSearchQuery query, CancellationToken cancellationToken = default);
    Task<ClaimDetailDto> GetDetailAsync(Guid claimId, CancellationToken cancellationToken = default);
}

public interface IDashboardService
{
    Task<DashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
}

public interface IClaimStatusService
{
    Task<ClaimDetailDto> UpdateStatusAsync(Guid claimId, UpdateClaimStatusRequest request, string actorDisplayName, CancellationToken cancellationToken = default);
}

public interface IClaimNotesActivityService
{
    Task<ClaimNoteDto> AddNoteAsync(Guid claimId, AddClaimNoteRequest request, string authorDisplayName, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClaimActivityDto>> GetActivityAsync(Guid claimId, CancellationToken cancellationToken = default);
}

public interface IClaimDocumentsService
{
    Task<ClaimDocumentDto> UploadAsync(Guid claimId, UploadClaimDocumentRequest request, Stream content, string actorDisplayName, CancellationToken cancellationToken = default);
    Task<StoredClaimDocument> DownloadAsync(Guid claimId, Guid documentId, CancellationToken cancellationToken = default);
}
