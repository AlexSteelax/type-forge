using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class RecordBuilderTests
{
    [Fact]
    public void RecordBuilder_Works()
    {
        var result = new RecordBuilder("ctx")
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void RecordStructBuilder_Works()
    {
        var result = new RecordStructBuilder(42)
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void RefStructBuilder_Works()
    {
        var result = new RefStructBuilder()
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }
}
