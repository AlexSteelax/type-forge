using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class TwoStageMultiBuilderTests
{
    private sealed class GroupFactory : IFactory<int, int, string>;
    private sealed class PairFactory : IFactory<int, int>;
    private sealed class WarmModule : IFactory<string>;

    [Fact]
    public void PrimaryTerminal_TakesNoOwnArguments()
    {
        var result = new TwoStageMultiBuilder()
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new GroupFactory())
            .LeftOptions(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void InheritedTerminal_OwnPairFactory()
    {
        var result = new TwoStageMultiBuilder()
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new GroupFactory())
            .LeftOptions(new Fuse<int>(false), new CustomOptions(), new PairFactory());

        Assert.True(result.Created);
    }

    [Fact]
    public void InheritedTerminal_OwnFreeGeneric()
    {
        var result = new TwoStageMultiBuilder()
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new GroupFactory())
            .LeftOptions<string>(new Fuse<int>(false), new CustomOptions(), new WarmModule());

        Assert.True(result.Created);
    }
}
