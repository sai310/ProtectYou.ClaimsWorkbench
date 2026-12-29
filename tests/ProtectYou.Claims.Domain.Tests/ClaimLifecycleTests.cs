using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.ValueObjects;

namespace ProtectYou.Claims.Domain.Tests;

public sealed class ClaimLifecycleTests
{
    [Theory]
    [InlineData(ClaimStatus.Open, ClaimStatus.InReview)]
    [InlineData(ClaimStatus.InReview, ClaimStatus.Open)]
    [InlineData(ClaimStatus.InReview, ClaimStatus.Closed)]
    public void TransitionTo_AllowedDemoTransition_ChangesStatusAndIncrementsVersion(
        ClaimStatus startingStatus,
        ClaimStatus requestedStatus)
    {
        var claim = CreateClaimInStatus(startingStatus);
        var currentVersion = claim.Version;

        claim.TransitionTo(requestedStatus);

        Assert.Equal(requestedStatus, claim.Status);
        Assert.Equal(currentVersion + 1, claim.Version);
    }

    [Theory]
    [InlineData(ClaimStatus.Open, ClaimStatus.Open)]
    [InlineData(ClaimStatus.Open, ClaimStatus.Closed)]
    [InlineData(ClaimStatus.InReview, ClaimStatus.InReview)]
    [InlineData(ClaimStatus.Closed, ClaimStatus.Open)]
    [InlineData(ClaimStatus.Closed, ClaimStatus.InReview)]
    [InlineData(ClaimStatus.Closed, ClaimStatus.Closed)]
    public void TransitionTo_DisallowedTransition_ThrowsAndLeavesClaimUnchanged(
        ClaimStatus startingStatus,
        ClaimStatus requestedStatus)
    {
        var claim = CreateClaimInStatus(startingStatus);
        var currentVersion = claim.Version;

        var error = Assert.Throws<ClaimStatusTransitionException>(() => claim.TransitionTo(requestedStatus));

        Assert.Equal(startingStatus, error.CurrentStatus);
        Assert.Equal(requestedStatus, error.RequestedStatus);
        Assert.Equal(startingStatus, claim.Status);
        Assert.Equal(currentVersion, claim.Version);
    }

    [Fact]
    public void TransitionTo_UnknownStatus_ThrowsArgumentOutOfRange()
    {
        var claim = CreateClaimInStatus(ClaimStatus.Open);

        Assert.Throws<ArgumentOutOfRangeException>(() => claim.TransitionTo((ClaimStatus)99));
        Assert.Equal(ClaimStatus.Open, claim.Status);
        Assert.Equal(0, claim.Version);
    }

    private static Claim CreateClaimInStatus(ClaimStatus status)
    {
        var claim = new Claim(
            Guid.NewGuid(),
            "CLM-TEST-001",
            ClaimType.Motor,
            "Fictional test claim",
            DateTimeOffset.UtcNow,
            "adjuster-demo",
            Guid.NewGuid(),
            null,
            new LiabilityExposure(100m, CurrencyCode.Create("USD")));

        if (status is ClaimStatus.InReview or ClaimStatus.Closed)
        {
            claim.TransitionTo(ClaimStatus.InReview);
        }

        if (status is ClaimStatus.Closed)
        {
            claim.TransitionTo(ClaimStatus.Closed);
        }

        return claim;
    }
}
