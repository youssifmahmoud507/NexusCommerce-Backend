using System.ComponentModel.DataAnnotations;

namespace NexusCommerce.IntegrationTests.Api.Host;

public sealed class TestBody
{
    [Required]
    public string? Name { get; set; }

    public int Quantity { get; set; }
}
