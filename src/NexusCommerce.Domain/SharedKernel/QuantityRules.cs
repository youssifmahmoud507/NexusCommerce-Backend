namespace NexusCommerce.Domain.SharedKernel;

/// <summary>Quantity cap per order line (decision D-13).</summary>
public static class QuantityRules
{
    public const int MinPerLine = 1;

    public const int MaxPerLine = 99;

    public static bool IsValid(int quantity) => quantity >= MinPerLine && quantity <= MaxPerLine;
}
