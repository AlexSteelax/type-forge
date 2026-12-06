using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class LazyResourceBuilderTests
{
    [Fact]
    public void HeavyResourceIsCreatedOnceAtTheTerminal()
    {
        var created = 0;
        Func<HeavyResource> factory = () =>
        {
            created++;
            return new HeavyResource();
        };

        var result = new LazyResourceBuilder()
            .PartitionBy<int, int>(static s => s)
            .Resource(factory)
            .Build(new Fuse<int>(false));

        Assert.Equal(1, created);
        Assert.True(result.Created);
    }
}
