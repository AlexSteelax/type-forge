using Steelax.TypeForge;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     The <c>[ConstructFor]</c> method returns <c>void</c>: the generated terminal method is void
///     too, simply forwarding the call.
/// </summary>
[TypeForgeBuilder]
public partial struct VoidBuilder
{
    enum StepNames
    {
        PickName,
        PickTemper
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    static void Build(
        string nickname,
        [StepFor(0)] string breed,
        [StepFor(1)] int temperament)
    {
        // side effect only
    }
}
