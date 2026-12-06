using Xunit;

namespace Steelax.TypeForge.Tests;

public class PresetSkipBuilderTests
{
    [Fact]
    public void WalkEveryStage_ExplicitTemperament()
    {
        var pet = new PresetSkipBuilder()
            .PickName("Siamese")
            .PickTemper(7)
            .Finish(true)
            .Build("Murka");

        Assert.Equal("Murka", pet.Nickname);
        Assert.Equal("Siamese", pet.Breed);
        Assert.Equal(7, pet.Temperament);
        Assert.True(pet.IsTailDocked);
    }

    [Fact]
    public void PresetVariant_JumpsStraightToNextStage()
    {
        // PickTemper is fully preset: the preset flavour skips the stage and pre-applies the
        // member value, landing directly on Finish.
        var pet = new PresetSkipBuilder()
            .PickName("Siamese")
            .Finish(true)
            .Build("Murka");

        Assert.Equal(5, pet.Temperament);
        Assert.True(pet.IsTailDocked);
    }

    [Fact]
    public void FreeVariant_StillAvailableAfterPresetStage()
    {
        var pet = new PresetSkipBuilder()
            .PickName("Siamese")
            .PickTemper(3)
            .Finish(false)
            .Build("Murka");

        Assert.Equal(3, pet.Temperament);
        Assert.False(pet.IsTailDocked);
    }
}
