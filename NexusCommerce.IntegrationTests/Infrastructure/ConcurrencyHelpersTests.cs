namespace NexusCommerce.IntegrationTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ConcurrencyHelpersTests
{
    [Fact]
    public async Task Gate_Wait_TimesOutWhenClosed() =>
        Assert.False(await new Gate().WaitAsync(TimeSpan.FromMilliseconds(50)));

    [Fact]
    public async Task Gate_Open_ReleasesWaiters()
    {
        var gate = new Gate();
        var waiter = gate.WaitAsync(TimeSpan.FromSeconds(5));

        gate.Open();

        Assert.True(await waiter);
        Assert.True(gate.IsOpen);
    }

    [Fact]
    public void DatabaseEnvironment_WithoutVariables_ReportsTheSkipReason()
    {
        if (DatabaseEnvironment.AnyConfigured) return;

        Assert.Contains("NEXUS_TEST_APP_CS_RCSI_OFF", DatabaseEnvironment.SkipReason);
        Assert.Empty(DatabaseEnvironment.Configured);
    }
}
