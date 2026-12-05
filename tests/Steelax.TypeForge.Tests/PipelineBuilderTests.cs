using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class PipelineBuilderTests
{
    private sealed class WarmFactory : IFactory<int, string>;
    private sealed class DrainFactory : IFactory<int, int, string>;
    private sealed class WarmAccumulatorFactory : IFactory<int, int, string>;

    [Fact]
    public void TwoStageChain_BuildsGroupedOutput()
    {
        var result = new PipelineBuilder()
            .PartitionBy<int, int>(static s => s)
            .Transform(new WarmFactory())
            .Drain(new DrainFactory())
            .LeftOptions(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void InheritedTerminal_UsableUnderDoneWithName()
    {
        var result = new PipelineBuilder()
            .PartitionBy<int, int>(static s => s)
            .Transform(new WarmFactory())
            .Drain(new DrainFactory())
            .Drained(new Fuse<int>(false), new CustomOptions(), new WarmAccumulatorFactory());

        Assert.True(result.Created);
    }
}
