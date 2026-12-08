namespace NexusCommerce.Domain.SharedKernel;

/// <summary>MVP is EGP only (decision D-13; SQL currency columns are char(3)).</summary>
public static class Currency
{
    public const string Egp = "EGP";

    public static bool IsSupported(string? code) => string.Equals(code, Egp, StringComparison.Ordinal);
}
