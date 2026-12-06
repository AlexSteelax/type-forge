using Xunit;

namespace Steelax.TypeForge.Tests.Stages;

public class PresetSkipBuilderTests
{
    [Fact]
    public void WalkEveryStage_ExplicitTemperament()
    {
        var result = new PresetSkipBuilder()
            .PickName("Siamese")
            .PickTemper(7)
            .Finish(true)
            .Build();

        Assert.Equal("Siamese:7:True", result);
    }

    [Fact]
    public void PresetVariant_JumpsStraightToNextStage()
    {
        // PickTemper is fully preset: the preset flavour skips the stage and pre-applies the
        // member value, landing directly on Finish.
        var result = new PresetSkipBuilder()
            .PickName("Siamese")
            .Finish(true)
            .Build();

        Assert.Equal("Siamese:5:True", result);
    }

    [Fact]
    public void FreeVariant_StillAvailableAfterPresetStage()
    {
        var result = new PresetSkipBuilder()
            .PickName("Siamese")
            .PickTemper(3)
            .Finish(false)
            .Build();

        Assert.Equal("Siamese:3:False", result);
    }
}
