namespace ProtectYou.Claims.Domain.Activity;

/// <summary>Immutable history entry written with its corresponding claim change.</summary>
public sealed class ClaimActivity
{
    public ClaimActivity(
        Guid id,
        Guid claimId,
        ClaimActivityType type,
        string summary,
        string actorDisplayName,
        DateTimeOffset occurredAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("An activity ID is required.", nameof(id));
        }

        if (claimId == Guid.Empty)
        {
            throw new ArgumentException("A claim ID is required.", nameof(claimId));
        }

        if (!Enum.IsDefined(typeof(ClaimActivityType), type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "The activity type is not supported.");
        }

        if (string.IsNullOrWhiteSpace(summary))
        {
            throw new ArgumentException("An activity summary is required.", nameof(summary));
        }

        if (string.IsNullOrWhiteSpace(actorDisplayName))
        {
            throw new ArgumentException("An actor display name is required.", nameof(actorDisplayName));
        }

        Id = id;
        ClaimId = claimId;
        Type = type;
        Summary = summary.Trim();
        ActorDisplayName = actorDisplayName.Trim();
        OccurredAt = occurredAt;
    }

    public Guid Id { get; }

    public Guid ClaimId { get; }

    public ClaimActivityType Type { get; }

    public string Summary { get; }

    public string ActorDisplayName { get; }

    public DateTimeOffset OccurredAt { get; }
}
