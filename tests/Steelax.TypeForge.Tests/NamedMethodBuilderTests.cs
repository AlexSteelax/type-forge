using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class NamedMethodBuilderTests
{
    private sealed class WarmFactory : IFactory<int, int, string>;

    [Fact]
    public void PrimaryTerminal_InvokesCreate()
    {
        var result = new NamedMethodBuilder()
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void InheritedTerminal_InvokesExecute()
    {
        var result = new NamedMethodBuilder()
            .PartitionBy<int, int>(static s => s)
            .Accumulate<string>(new Fuse<int>(false), new CustomOptions(), new WarmFactory());

        Assert.True(result.Created);
    }
}
