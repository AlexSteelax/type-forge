using Xunit;

namespace Steelax.TypeForge.Tests;

public class PresetBuilderTests
{
    [Fact]
    public void PresetVariants_UseBuilderMembers()
    {
        var pet = new PresetBuilder()
            .PickName()
            .PickTemper()
            .Build("Murka");

        Assert.Equal("Mixed", pet.Breed);
        Assert.Equal(5, pet.Temperament);
    }

    [Fact]
    public void FreeVariants_AcceptExplicitArguments()
    {
        var pet = new PresetBuilder()
            .PickName("Siamese")
            .PickTemper(7)
            .Build("Murka");

        Assert.Equal("Siamese", pet.Breed);
        Assert.Equal(7, pet.Temperament);
    }
}
