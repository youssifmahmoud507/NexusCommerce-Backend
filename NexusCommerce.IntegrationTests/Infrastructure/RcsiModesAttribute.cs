using System.Reflection;
using Xunit.Sdk;

namespace NexusCommerce.IntegrationTests.Infrastructure;

/// <summary>Supplies one row per configured RCSI database (OFF and/or ON).</summary>
public sealed class RcsiModesAttribute : DataAttribute
{
    public override IEnumerable<object[]> GetData(MethodInfo testMethod) =>
        DatabaseEnvironment.Configured.Select(c => new object[] { c.Mode });
}

