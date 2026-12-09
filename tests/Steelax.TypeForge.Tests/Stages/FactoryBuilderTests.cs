using Xunit;

namespace Steelax.TypeForge.Tests.Stages;

public class FactoryBuilderTests
{
    [Fact]
    public void StaticEntry_NoInstanceNeeded()
    {
        // The factory entry method is static: the chain starts without `new`.
        var result = FactoryBuilder.SetName("h264").SetPriority(3).Build();

        Assert.Equal("h264:3", result);
    }

    [Fact]
    public void StaticEntry_CanBeUsedFromAHandedType()
    {
        var result = FactoryBuilder.SetName("av1").SetPriority(7).Build();

        Assert.Equal("av1:7", result);
    }
}
