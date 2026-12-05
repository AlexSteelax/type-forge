using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class ClassBuilderTests
{
    [Fact]
    public void ClassBuilder_InstanceBuild_ContextAvailable()
    {
        var result = new ClassBuilder("ctx")
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }
}
