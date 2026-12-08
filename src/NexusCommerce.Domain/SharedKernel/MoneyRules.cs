namespace NexusCommerce.Domain.SharedKernel;

/// <summary>
/// Money bounds mirroring the SQL package B0 domain: 0 .. 10^11 cents (EGP 1,000,000,000.00),
/// scale 2 (sql/10_types_functions.sql header and fn_B0_F).
/// </summary>
public static class MoneyRules
{
    public const decimal MaxAmount = 1_000_000_000.00m;

    public const int Scale = 2;

    /// <summary>0 &lt;= amount &lt;= MaxAmount and at most 2 decimal places.</summary>
    public static bool IsValid(decimal amount) =>
        amount >= 0m && amount <= MaxAmount && HasAtMostTwoDecimals(amount);

    /// <summary>Unit price variant: strictly greater than zero (D-13).</summary>
    public static bool IsValidPositive(decimal amount) => amount > 0m && IsValid(amount);

    private static bool HasAtMostTwoDecimals(decimal amount) =>
        decimal.Round(amount, Scale, MidpointRounding.ToZero) == amount;
}
