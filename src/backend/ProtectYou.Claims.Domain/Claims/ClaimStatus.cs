namespace ProtectYou.Claims.Domain.Claims;

/// <summary>
/// Minimal demo lifecycle from architecture.md. These values are an assessment
/// assumption, not a statement of an insurer's production workflow.
/// </summary>
public enum ClaimStatus
{
    Open = 0,
    InReview = 1,
    Closed = 2
}
