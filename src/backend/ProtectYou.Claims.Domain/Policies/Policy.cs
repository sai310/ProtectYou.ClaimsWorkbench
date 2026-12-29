namespace ProtectYou.Claims.Domain.Policies;

/// <summary>Policy reference displayed with a claim; policy administration is out of scope.</summary>
public sealed class Policy
{
    private Policy() { }

    public Policy(Guid id, string policyReference)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("A policy ID is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(policyReference))
        {
            throw new ArgumentException("A policy reference is required.", nameof(policyReference));
        }

        Id = id;
        PolicyReference = policyReference.Trim();
    }

    public Guid Id { get; private set; }

    public string PolicyReference { get; private set; } = string.Empty;
}
