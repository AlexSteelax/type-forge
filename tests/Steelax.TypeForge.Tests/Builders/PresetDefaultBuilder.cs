using Steelax.TypeForge;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     A stage combining both mechanisms: one parameter carries <c>[Preset(name)]</c> (value preset)
///     while a sibling parameter carries an ordinary C# default value. The preset flavour of the
///     transition substitutes the member value and still forwards the sibling's default, so
///     <c>PickTemper()</c> uses the preset temperament and the default <c>hasTail</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct PresetDefaultBuilder
{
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
        [StepFor(0)] string breed,
        [StepFor(1), Preset(nameof(DefaultTemperament))] int temperament,
        [StepFor(1)] bool hasTail = true)
    {
        return new Pet(nickname, breed, temperament, hasTail);
    }
}
