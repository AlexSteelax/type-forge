using Xunit;

namespace Steelax.TypeForge.Tests.Stages;

public class ConstraintModifierBuilderTests
{
    [Fact]
    public void ConstraintModifiers_AreTransferredAndCallable()
    {
        // int satisfies unmanaged, Factory has a parameterless ctor (new()), "ref" is a class.
        var result = new ConstraintModifierBuilder()
            .PickKey(42, new Factory(), "ref")
            .Build();

        Assert.Equal("ref:42:Factory", result);
    }
}

public sealed class Factory
{
    public override string ToString() => "Factory";
}
