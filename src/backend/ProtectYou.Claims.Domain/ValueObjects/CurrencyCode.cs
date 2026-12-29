using System.Globalization;

namespace ProtectYou.Claims.Domain.ValueObjects;

/// <summary>
/// Canonical ISO 4217 currency code. It normalizes casing and accepts only
/// three-letter codes present in the platform's RegionInfo currency data.
/// It performs no exchange-rate conversion.
/// </summary>
public sealed record CurrencyCode
{
    private static readonly HashSet<string> KnownCodes = LoadKnownCurrencyCodes();

    private CurrencyCode(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static CurrencyCode Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A currency code is required.", nameof(value));
        }

        var normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length != 3 || normalized.Any(character => character is < 'A' or > 'Z'))
        {
            throw new ArgumentException("A currency code must be a three-letter ISO 4217 code.", nameof(value));
        }

        if (!KnownCodes.Contains(normalized))
        {
            throw new ArgumentException($"'{normalized}' is not a recognized ISO 4217 currency code.", nameof(value));
        }

        return new CurrencyCode(normalized);
    }

    public override string ToString() => Value;

    private static HashSet<string> LoadKnownCurrencyCodes()
    {
        var codes = new HashSet<string>(StringComparer.Ordinal);

        foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
        {
            try
            {
                var code = new RegionInfo(culture.Name).ISOCurrencySymbol;
                if (code.Length == 3 && code.All(character => character is >= 'A' and <= 'Z'))
                {
                    codes.Add(code);
                }
            }
            catch (ArgumentException)
            {
                // Some platform culture entries do not map to a RegionInfo.
                // They are not usable currency identifiers for this value object.
            }
        }

        return codes;
    }
}
