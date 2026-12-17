using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests.Defaults;

public class EnumDefaultBuilderTests
{
    [Fact]
    public void EnumDefault_UsedWhenArgumentOmitted()
    {
        Assert.Equal(
            "Anonymous:Vanilla",
            new EnumDefaultBuilder().PickFlavor().Build());
    }

    [Fact]
    public void EnumDefault_OverriddenByExplicitArgument()
    {
        Assert.Equal(
            "Anonymous:Chocolate",
            new EnumDefaultBuilder().PickFlavor(Flavor.Chocolate).Build());
    }
}
