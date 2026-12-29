namespace ProtectYou.Claims.Domain.ValueObjects;

/// <summary>
/// A claim's outstanding liability amount and currency as one value. Amounts
/// are non-negative; callers must group by Currency before summing and must
/// never add different currencies without an explicit conversion source.
/// </summary>
public sealed record LiabilityExposure
{
    public LiabilityExposure(decimal amount, CurrencyCode currency)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Liability exposure cannot be negative.");
        }

        ArgumentNullException.ThrowIfNull(currency);

        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public CurrencyCode Currency { get; }
}
