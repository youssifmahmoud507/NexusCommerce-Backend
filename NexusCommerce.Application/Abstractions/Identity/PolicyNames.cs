namespace NexusCommerce.Application.Abstractions.Identity
{
    /// <summary>Role-claim policies registered by Foundation. ActiveUser and SellerOwner come from Modules 2 and 3.</summary>
    public static class PolicyNames
    {
        public const string Authenticated = "Authenticated";
        public const string Admin = "Admin";
        public const string Finance = "Finance";
        public const string Support = "Support";
        public const string Inspector = "Inspector";
        public const string AdminOrSupport = "AdminOrSupport";
        public const string FinanceOrAdmin = "FinanceOrAdmin";
    }


}
