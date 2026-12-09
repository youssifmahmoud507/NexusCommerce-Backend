namespace NexusCommerce.IntegrationTests.Infrastructure;

public static class ApiClientFactory
{
    public static HttpClient Anonymous(this NexusApiFactory factory) => factory.CreateClient();

    public static HttpClient AsUser(this NexusApiFactory factory, Guid userId, params string[] roles)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User", userId.ToString());
        if (roles.Length > 0) client.DefaultRequestHeaders.Add("X-Test-Roles", string.Join(",", roles));
        return client;
    }

    /// <summary>An authenticated guest identity that has no user id (guest checkout flows).</summary>
    public static HttpClient AsGuest(this NexusApiFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Guest", "true");
        return client;
    }
}
