using Xunit;

namespace Steelax.TypeForge.Tests.Presets;

public class GenericPresetBuilderTests
{
    [Fact]
    public void GenericFactories_UsedByPresetVariants()
    {
        var result = new GenericPresetBuilder()
            .PickKey<int>()
            .PickValue<string>()
            .Build();

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void FreeVariants_AcceptExplicitArguments()
    {
        var result = new GenericPresetBuilder()
            .PickKey<int>(0)
            .PickValue<string>("x")
            .Build();

        Assert.True((bool)result.Created);
    }
}
