using Microsoft.Extensions.Time.Testing;
using NexusCommerce.Infrastructure.Ids;

namespace NexusCommerce.UnitTests.Application;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class UuidV7IdGeneratorTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private static long TimestampMs(Guid id)
    {
        var bytes = id.ToByteArray(bigEndian: true);
        long ms = 0;
        for (var i = 0; i < 6; i++) ms = (ms << 8) | bytes[i];
        return ms;
    }

    // U-12
    [Fact]
    public void NewId_HasVersion7AndRfcVariant()
    {
        var generator = new UuidV7IdGenerator(new FakeTimeProvider(Start));

        var bytes = generator.NewId().ToByteArray(bigEndian: true);

        Assert.Equal(7, bytes[6] >> 4);
        Assert.Equal(0x80, bytes[8] & 0xC0);
    }

    [Fact]
    public void NewId_CarriesTheFakeClockMilliseconds()
    {
        var clock = new FakeTimeProvider(Start);
        var generator = new UuidV7IdGenerator(clock);

        Assert.Equal(Start.ToUnixTimeMilliseconds(), TimestampMs(generator.NewId()));
    }

    [Fact]
    public void NewId_TenThousandAtOneInstant_AreUnique()
    {
        var generator = new UuidV7IdGenerator(new FakeTimeProvider(Start));

        var ids = Enumerable.Range(0, 10_000).Select(_ => generator.NewId()).ToList();

        Assert.Equal(10_000, ids.Distinct().Count());
    }

    [Fact]
    public void NewId_AcrossMilliseconds_IsOrdered()
    {
        var clock = new FakeTimeProvider(Start);
        var generator = new UuidV7IdGenerator(clock);

        var first = generator.NewId();
        clock.Advance(TimeSpan.FromMilliseconds(1));
        var second = generator.NewId();
        clock.Advance(TimeSpan.FromMilliseconds(1));
        var third = generator.NewId();

        Assert.True(Compare(first, second) < 0);
        Assert.True(Compare(second, third) < 0);
    }

    // no-throw version of "null TimeProvider": falls back to the system clock
    [Fact]
    public void NullTimeProvider_FallsBackToSystemClock()
    {
        var generator = new UuidV7IdGenerator(null!);

        var bytes = generator.NewId().ToByteArray(bigEndian: true);

        Assert.Equal(7, bytes[6] >> 4);
    }

    private static int Compare(Guid a, Guid b) =>
        a.ToByteArray(bigEndian: true).AsSpan().SequenceCompareTo(b.ToByteArray(bigEndian: true));
}
