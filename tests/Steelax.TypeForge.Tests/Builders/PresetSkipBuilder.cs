using Steelax.TypeForge;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     A fully <c>[Preset]</c> stage in the middle of the chain is skipped by the preset variant:
///     <c>PickTemper()</c> goes straight to the next useful stage, carrying the member value forward.
/// </summary>
[TypeForgeBuilder]
public partial struct PresetSkipBuilder
{
    private static readonly int DefaultTemperament = 5;

    enum StepNames
    {
        PickName,
        PickTemper,
        Finish
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    [StepWith(2, nameof(StepNames.Finish))]
    static Pet Build(
        string nickname,
        [StepFor(0)] string breed,
        [StepFor(1), Preset(nameof(DefaultTemperament))] int temperament,
        [StepFor(2)] bool hasTail)
    {
        return new Pet(nickname, breed, temperament, hasTail);
    }
}
