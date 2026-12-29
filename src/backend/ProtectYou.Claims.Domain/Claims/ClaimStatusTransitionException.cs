namespace ProtectYou.Claims.Domain.Claims;

/// <summary>Raised when a claim status change is outside the demo lifecycle.</summary>
public sealed class ClaimStatusTransitionException : InvalidOperationException
{
    public ClaimStatusTransitionException(ClaimStatus currentStatus, ClaimStatus requestedStatus)
        : base($"A claim cannot transition from {currentStatus} to {requestedStatus}.")
    {
        CurrentStatus = currentStatus;
        RequestedStatus = requestedStatus;
    }

    public ClaimStatus CurrentStatus { get; }

    public ClaimStatus RequestedStatus { get; }
}
