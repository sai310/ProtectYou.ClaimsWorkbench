namespace ProtectYou.Claims.Domain.ValueObjects;

/// <summary>
/// A claim's outstanding liability amount and currency as one value. Amounts
/// are non-negative; callers must group by Currency before summing and must
/// never add different currencies without an explicit conversion source.
/// </summary>
public sealed record LiabilityExposure
{
    // Used by EF Core when materializing the owned value object.
    private LiabilityExposure()
    {
    }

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

    public decimal Amount { get; private set; }

    public CurrencyCode Currency { get; private set; } = null!;
}
