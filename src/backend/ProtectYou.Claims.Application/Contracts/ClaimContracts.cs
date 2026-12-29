using ProtectYou.Claims.Domain.Activity;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.Documents;

namespace ProtectYou.Claims.Application.Contracts;

public sealed record ClaimSearchQuery(string? Query, ClaimStatus? Status, ClaimType? Type, int Page = 1, int PageSize = 20);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record ClaimListItemDto(
    Guid Id, string ClaimReference, ClaimType Type, ClaimStatus Status, string ClaimantName,
    DateTimeOffset ReportedAt, decimal OutstandingLiabilityAmount, string CurrencyCode, int Version);

public sealed record ClaimantDto(Guid Id, string FullName, string? Email, string? Phone);
public sealed record PolicyDto(Guid Id, string PolicyReference);
public sealed record ClaimNoteDto(Guid Id, Guid ClaimId, string Body, string AuthorDisplayName, DateTimeOffset CreatedAt);
public sealed record ClaimActivityDto(Guid Id, Guid ClaimId, ClaimActivityType Type, string Summary, string ActorDisplayName, DateTimeOffset OccurredAt);
public sealed record ClaimDocumentDto(Guid Id, Guid ClaimId, string OriginalFilename, string ContentType, long SizeBytes, DateTimeOffset CreatedAt);

public sealed record ClaimDetailDto(
    Guid Id, string ClaimReference, ClaimType Type, ClaimStatus Status, string Summary,
    DateTimeOffset ReportedAt, string AssignedAdjuster, ClaimantDto Claimant, PolicyDto? Policy,
    decimal OutstandingLiabilityAmount, string CurrencyCode, int Version,
    IReadOnlyList<ClaimNoteDto> Notes, IReadOnlyList<ClaimActivityDto> Activity,
    IReadOnlyList<ClaimDocumentDto> Documents);

public sealed record ExposureByCurrencyDto(string CurrencyCode, decimal Amount);
public sealed record DashboardDto(int OpenCount, int InReviewCount, int ClosedCount, IReadOnlyList<ExposureByCurrencyDto> ExposureByCurrency);
public sealed record UpdateClaimStatusRequest(ClaimStatus Status, int Version);
public sealed record AddClaimNoteRequest(string Body);
public sealed record UploadClaimDocumentRequest(string OriginalFilename, string ContentType, long SizeBytes);
public sealed record StoredClaimDocument(ClaimDocumentDto Metadata, Stream Content);

public sealed class ApplicationValidationException : Exception
{
    public ApplicationValidationException(string message) : base(message) { }
}

public sealed class ApplicationPayloadTooLargeException : Exception
{
    public ApplicationPayloadTooLargeException(string message) : base(message) { }
}

public sealed class ApplicationNotFoundException : Exception
{
    public ApplicationNotFoundException(string resource, Guid id) : base($"{resource} '{id}' was not found.") { }
}

public sealed class ApplicationConflictException : Exception
{
    public ApplicationConflictException(string message, Exception? innerException = null) : base(message, innerException) { }
}

public sealed class ApplicationConcurrencyException : Exception
{
    public ApplicationConcurrencyException(string message, Exception? innerException = null) : base(message, innerException) { }
}

public sealed class DocumentStorageException : Exception
{
    public DocumentStorageException(string message) : base(message) { }
}
