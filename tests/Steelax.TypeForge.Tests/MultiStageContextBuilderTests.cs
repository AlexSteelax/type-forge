using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class MultiStageContextBuilderTests
{
    [Fact]
    public void InstanceBuild_ContextThreadedThroughStages()
    {
        // The builder instance (with its context) is carried through StageArgs and Stage1Args,
        // so the terminal call on the last stage invokes _builder.Build(...).
        var result = new MultiStageContextBuilder<string>("ctx")
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }
}
