using ProtectYou.Claims.Domain.ValueObjects;

namespace ProtectYou.Claims.Domain.Claims;

/// <summary>
/// Claim aggregate root. It owns claim identity, current status, and the
/// monotonically increasing version used later for optimistic concurrency.
/// </summary>
public sealed class Claim
{
    // EF Core can materialize the aggregate without taking a dependency on EF.
    private Claim()
    {
    }

    public Claim(
        Guid id,
        string claimReference,
        ClaimType type,
        string summary,
        DateTimeOffset reportedAt,
        string assignedAdjuster,
        Guid claimantId,
        Guid? policyId,
        LiabilityExposure outstandingLiability)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A claim ID is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(claimReference))
        {
            throw new ArgumentException("A claim reference is required.", nameof(claimReference));
        }

        if (!Enum.IsDefined(typeof(ClaimType), type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "The claim type is not supported.");
        }

        if (string.IsNullOrWhiteSpace(summary))
        {
            throw new ArgumentException("A claim summary is required.", nameof(summary));
        }

        if (string.IsNullOrWhiteSpace(assignedAdjuster))
        {
            throw new ArgumentException("An assigned adjuster is required.", nameof(assignedAdjuster));
        }

        if (claimantId == Guid.Empty)
        {
            throw new ArgumentException("A claimant ID is required.", nameof(claimantId));
        }

        if (policyId == Guid.Empty)
        {
            throw new ArgumentException("An optional policy ID cannot be empty.", nameof(policyId));
        }

        ArgumentNullException.ThrowIfNull(outstandingLiability);

        Id = id;
        ClaimReference = claimReference.Trim();
        Type = type;
        Summary = summary.Trim();
        ReportedAt = reportedAt;
        AssignedAdjuster = assignedAdjuster.Trim();
        ClaimantId = claimantId;
        PolicyId = policyId;
        OutstandingLiability = outstandingLiability;
        Status = ClaimStatus.Open;
        Version = 0;
    }

    public Guid Id { get; private set; }

    public string ClaimReference { get; private set; } = string.Empty;

    public ClaimType Type { get; private set; }

    public ClaimStatus Status { get; private set; }

    public string Summary { get; private set; } = string.Empty;

    public DateTimeOffset ReportedAt { get; private set; }

    public string AssignedAdjuster { get; private set; } = string.Empty;

    public Guid ClaimantId { get; private set; }

    public Guid? PolicyId { get; private set; }

    public LiabilityExposure OutstandingLiability { get; private set; } = null!;

    /// <summary>Incremented only after a valid status transition.</summary>
    public int Version { get; private set; }

    /// <summary>
    /// Applies the architecture's demo-only transitions: Open → InReview,
    /// InReview → Open/Closed. Closed is terminal. A repeated status is not a
    /// transition and is rejected.
    /// </summary>
    public void TransitionTo(ClaimStatus requestedStatus)
    {
        if (!Enum.IsDefined(typeof(ClaimStatus), requestedStatus))
        {
            throw new ArgumentOutOfRangeException(
                nameof(requestedStatus),
                requestedStatus,
                "The requested claim status is not supported.");
        }

        var isAllowed = (Status, requestedStatus) switch
        {
            (ClaimStatus.Open, ClaimStatus.InReview) => true,
            (ClaimStatus.InReview, ClaimStatus.Open) => true,
            (ClaimStatus.InReview, ClaimStatus.Closed) => true,
            _ => false
        };

        if (!isAllowed)
        {
            throw new ClaimStatusTransitionException(Status, requestedStatus);
        }

        Status = requestedStatus;
        Version = checked(Version + 1);
    }
}
