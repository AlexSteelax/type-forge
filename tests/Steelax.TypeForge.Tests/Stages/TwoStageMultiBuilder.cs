using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Stages;

/// <summary>
///     A two-stage chain with three terminal paths on the trailing "undefined" stage: the primary
///     takes only the chain fields, the first inherited path adds its own argument, and the second
///     inherited path adds its own free generic.
/// </summary>
[TypeForgeBuilder]
public partial struct TwoStageMultiBuilder
{
    enum StepNames
    {
        PickName,
        PickTemper
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    static Pet Build(string nickname, [StepFor(0)] string breed, [StepFor(1)] int temperament)
    {
        return new Pet(nickname, breed, temperament, IsTailDocked: false);
    }

    [ConstructFor(inherit = true)]
    static Pet Build(string nickname, string breed, int temperament, bool hasTail)
    {
        return new Pet(nickname, breed, temperament, hasTail);
    }

    [ConstructFor(inherit = true)]
    static Pet Build<TWarm>(string nickname, string breed, int temperament, TWarm warm)
    {
        _ = warm;
        return new Pet(nickname, breed, temperament, IsTailDocked: true);
    }
}
