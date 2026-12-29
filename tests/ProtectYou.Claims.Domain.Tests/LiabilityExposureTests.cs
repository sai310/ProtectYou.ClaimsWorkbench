using ProtectYou.Claims.Domain.ValueObjects;

namespace ProtectYou.Claims.Domain.Tests;

public sealed class LiabilityExposureTests
{
    [Fact]
    public void Constructor_ZeroAmount_IsValid()
    {
        var exposure = new LiabilityExposure(0m, CurrencyCode.Create("USD"));

        Assert.Equal(0m, exposure.Amount);
        Assert.Equal("USD", exposure.Currency.Value);
    }

    [Fact]
    public void Constructor_NegativeAmount_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new LiabilityExposure(-0.01m, CurrencyCode.Create("USD")));
    }

    [Theory]
    [InlineData("usd", "USD")]
    [InlineData(" inr ", "INR")]
    public void CurrencyCodeCreate_NormalizesKnownCurrency(string input, string expected)
    {
        var currency = CurrencyCode.Create(input);

        Assert.Equal(expected, currency.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("US1")]
    [InlineData("ZZZ")]
    public void CurrencyCodeCreate_RejectsInvalidOrUnknownCurrency(string input)
    {
        Assert.Throws<ArgumentException>(() => CurrencyCode.Create(input));
    }

    [Fact]
    public void LiabilityExposure_EqualityIncludesCurrency()
    {
        var usd = new LiabilityExposure(25m, CurrencyCode.Create("USD"));
        var inr = new LiabilityExposure(25m, CurrencyCode.Create("INR"));

        Assert.NotEqual(usd, inr);
    }
}
