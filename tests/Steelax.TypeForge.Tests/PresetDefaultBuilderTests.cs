using Xunit;

namespace Steelax.TypeForge.Tests;

public class PresetDefaultBuilderTests
{
    [Fact]
    public void PresetFlavour_UsesMemberAndSiblingDefault()
    {
        var pet = new PresetDefaultBuilder()
            .PickName("Siamese")
            .PickTemper()
            .Build("Murka");

        Assert.Equal("Siamese", pet.Breed);
        Assert.Equal(5, pet.Temperament);
        Assert.True(pet.IsTailDocked);
    }

    [Fact]
    public void PresetFlavour_SiblingDefaultOverridden()
    {
        var pet = new PresetDefaultBuilder()
            .PickName("Siamese")
            .PickTemper(false)
            .Build("Murka");

        Assert.Equal(5, pet.Temperament);
        Assert.False(pet.IsTailDocked);
    }

    [Fact]
    public void FreeFlavour_ExplicitTemperament_UsesSiblingDefault()
    {
        var pet = new PresetDefaultBuilder()
            .PickName("Siamese")
            .PickTemper(7)
            .Build("Murka");

        Assert.Equal(7, pet.Temperament);
        Assert.True(pet.IsTailDocked);
    }

    [Fact]
    public void FreeFlavour_EverythingExplicit()
    {
        var pet = new PresetDefaultBuilder()
            .PickName("Siamese")
            .PickTemper(7, false)
            .Build("Murka");

        Assert.Equal("Siamese", pet.Breed);
        Assert.Equal(7, pet.Temperament);
        Assert.False(pet.IsTailDocked);
    }
}
