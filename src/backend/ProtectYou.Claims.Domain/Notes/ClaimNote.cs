namespace ProtectYou.Claims.Domain.Notes;

/// <summary>Immutable, append-only note data associated with one claim.</summary>
public sealed class ClaimNote
{
    public ClaimNote(Guid id, Guid claimId, string body, string authorDisplayName, DateTimeOffset createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A note ID is required.", nameof(id));
        }

        if (claimId == Guid.Empty)
        {
            throw new ArgumentException("A claim ID is required.", nameof(claimId));
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            throw new ArgumentException("A note body is required.", nameof(body));
        }

        if (string.IsNullOrWhiteSpace(authorDisplayName))
        {
            throw new ArgumentException("An author display name is required.", nameof(authorDisplayName));
        }

        Id = id;
        ClaimId = claimId;
        Body = body.Trim();
        AuthorDisplayName = authorDisplayName.Trim();
        CreatedAt = createdAt;
    }

    public Guid Id { get; }

    public Guid ClaimId { get; }

    public string Body { get; }

    public string AuthorDisplayName { get; }

    public DateTimeOffset CreatedAt { get; }
}
