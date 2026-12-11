namespace NexusCommerce.Application.Abstractions.Identity;

public static class WellKnownIds
{
    /// <summary>System user from sql/60_seed_reference_data.sql. A non-login account (locked out).</summary>
    public static readonly Guid SystemUserId = new("00000000-0000-0000-0000-000000000001");
}
