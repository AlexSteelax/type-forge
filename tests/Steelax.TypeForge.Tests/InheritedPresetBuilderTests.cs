using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class InheritedPresetBuilderTests
{
    private sealed class WarmFactory : IFactory<int, int, RestrictedStruct<int>>;
    private sealed class WarmFactoryExplicit : IFactory<int, int, ExplicitWarm>;
    private readonly record struct ExplicitWarm : IRestrictedStruct<int>;

    [Fact]
    public void PrimaryTerminal_TakesNoArguments()
    {
        var result = new InheritedPresetBuilder()
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void InheritedTerminal_FreeGenericFlavour()
    {
        var result = new InheritedPresetBuilder()
            .PartitionBy<int, int>(static s => s)
            .Accumulate<ExplicitWarm>(new Fuse<int>(false), new CustomOptions(), new WarmFactoryExplicit());

        Assert.True(result.Created);
    }

    [Fact]
    public void InheritedTerminal_PresetFlavour()
    {
        var result = new InheritedPresetBuilder()
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new Fuse<int>(false), new CustomOptions(), new WarmFactory());

        Assert.True(result.Created);
    }
}
