using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.UnitTests.Domain;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class EntityAndCurrencyTests
{
    private sealed class A(Guid id) : Entity(id) {
    }
    private sealed class B(Guid id) : Entity(id) {
    }

    [Fact]
    public void Entities_SameTypeAndId_AreEqual()
    {
        var id = Guid.NewGuid();

        Assert.True(new A(id) == new A(id));
        Assert.Equal(new A(id).GetHashCode(), new A(id).GetHashCode());
    }

    [Fact]
    public void Entities_DifferentTypeOrId_AreNotEqual()
    {
        var id = Guid.NewGuid();

        Assert.False(new A(id).Equals(new B(id)));
        Assert.True(new A(Guid.NewGuid()) != new A(Guid.NewGuid()));
    }

    [Fact]
    public void Entities_EmptyId_AreOnlyEqualToThemselves()
    {
        var first = new A(Guid.Empty);

        Assert.True(first.Equals(first));
        Assert.False(first.Equals(new A(Guid.Empty)));
    }

    [Theory]
    [InlineData("EGP", true)]
    [InlineData("egp", false)]
    [InlineData("USD", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Currency_IsSupported_OnlyExactEgp(string? code, bool expected) =>
        Assert.Equal(expected, Currency.IsSupported(code));
}
