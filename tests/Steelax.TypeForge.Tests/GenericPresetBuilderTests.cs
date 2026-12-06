using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class GenericPresetBuilderTests
{
    [Fact]
    public void GenericFactories_UsedByPresetVariants()
    {
        var result = new GenericPresetBuilder()
            .PickKey<int>()
            .PickValue<string>()
            .Build(new Fuse<string>(false));

        Assert.True(result.Created);
    }

    [Fact]
    public void FreeVariants_AcceptExplicitArguments()
    {
        var result = new GenericPresetBuilder()
            .PickKey<int>(0)
            .PickValue<string>("x")
            .Build(new Fuse<string>(false));

        Assert.True(result.Created);
    }
}
