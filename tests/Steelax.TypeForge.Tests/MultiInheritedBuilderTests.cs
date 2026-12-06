using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class MultiInheritedBuilderTests
{
    [Fact]
    public void PrimaryTerminal_NamedAfterPrimary()
    {
        var result = new MultiInheritedBuilder()
            .PartitionBy<int, int>(static s => s)
            .Build(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void FirstInheritedTerminal_AsCat()
    {
        var result = new MultiInheritedBuilder()
            .PartitionBy<int, int>(static s => s)
            .AsCat(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void SecondInheritedTerminal_AsDog()
    {
        var result = new MultiInheritedBuilder()
            .PartitionBy<int, int>(static s => s)
            .AsDog(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }
}
