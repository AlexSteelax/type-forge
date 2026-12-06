using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Presets;

/// <summary>
///     <c>[Preset]</c> on <c>[StepFor]</c> parameters: each transition is generated with the
///     parameter explicit (free) and without it (preset), using the builder's <c>const</c>/
///     <c>static readonly</c> member value. A sibling parameter carries an ordinary C# default,
///     which the preset flavour still forwards.
/// </summary>
[TypeForgeBuilder]
public partial struct PresetBuilder
{
    private const string DefaultBreed = "Mixed";
    private static readonly int DefaultTemperament = 5;

    enum StepNames
    {
        PickName,
        PickTemper
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    static Pet Build(
        string nickname,
        [StepFor(0), Preset(nameof(DefaultBreed))] string breed,
        [StepFor(1), Preset(nameof(DefaultTemperament))] int temperament,
        [StepFor(1)] bool hasTail = true)
    {
        return new Pet(nickname, breed, temperament, hasTail);
    }
}
