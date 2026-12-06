using Steelax.TypeForge;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     Parameters with default values on the <c>[ConstructFor]</c> method are copied verbatim onto the
///     generated stage methods, so callers can omit them: <c>PickName()</c>, <c>PickTemper()</c> and
///     <c>Build()</c> all use the declared defaults.
/// </summary>
[TypeForgeBuilder]
public partial struct DefaultValuesBuilder
{
    enum StepNames
    {
        PickName,
        PickTemper
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    static Pet Build(
        string nickname = "Anonymous",
        [StepFor(0)] string breed = "Mixed",
        [StepFor(1)] int temperament = 5)
    {
        return new Pet(nickname, breed, temperament, IsTailDocked: false);
    }
}
