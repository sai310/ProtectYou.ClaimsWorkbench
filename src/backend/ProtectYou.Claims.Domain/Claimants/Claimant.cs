namespace ProtectYou.Claims.Domain.Claimants;

/// <summary>Minimal claimant identity and optional contact data for claim detail.</summary>
public sealed class Claimant
{
    private Claimant() { }

    public Claimant(Guid id, string fullName, string? email = null, string? phone = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A claimant ID is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("A claimant name is required.", nameof(fullName));
        }

        Id = id;
        FullName = fullName.Trim();
        Email = NormalizeOptional(email);
        Phone = NormalizeOptional(phone);
    }

    public Guid Id { get; private set; }

    public string FullName { get; private set; } = string.Empty;

    public string? Email { get; private set; }

    public string? Phone { get; private set; }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
