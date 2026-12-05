using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class RenamedTerminalBuilderTests
{
    private sealed class PairFactory : IFactory<int, int>;
    private sealed class WarmFactory : IFactory<int, int, string>;

    [Fact]
    public void PrimaryTerminal_KeepsDerivedName()
    {
        var result = new RenamedTerminalBuilder()
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new PairFactory())
            .LeftOptions(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void InheritedTerminal_UsableUnderDoneWithName()
    {
        var result = new RenamedTerminalBuilder()
            .PartitionBy<int, int>(static s => s)
            .Accumulate(new PairFactory())
            .AccumulateWarm<string>(new Fuse<int>(false), new WarmFactory(), new CustomOptions());

        Assert.True(result.Created);
    }
}
