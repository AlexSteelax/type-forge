using Xunit;

namespace Steelax.TypeForge.Tests.Presets;

public class PresetBuilderTests
{
    [Fact]
    public void PresetVariants_UseBuilderMembersAndSiblingDefault()
    {
        var pet = new PresetBuilder()
            .PickName()
            .PickTemper()
            .Build("Murka");

        Assert.Equal((string?)"Mixed", (string?)pet.Breed);
        Assert.Equal(5, pet.Temperament);
        Assert.True((bool)pet.IsTailDocked);
    }

    [Fact]
    public void FreeVariants_AcceptExplicitArguments()
    {
        var pet = new PresetBuilder()
            .PickName("Siamese")
            .PickTemper(7)
            .Build("Murka");

        Assert.Equal((string?)"Siamese", (string?)pet.Breed);
        Assert.Equal(7, pet.Temperament);
        Assert.True((bool)pet.IsTailDocked);
    }

    [Fact]
    public void PresetFlavour_SiblingDefaultOverridden()
    {
        var pet = new PresetBuilder()
            .PickName("Siamese")
            .PickTemper(false)
            .Build("Murka");

        Assert.Equal((string?)"Siamese", (string?)pet.Breed);
        Assert.Equal(5, pet.Temperament);
        Assert.False((bool)pet.IsTailDocked);
    }
}
