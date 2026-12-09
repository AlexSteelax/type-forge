namespace Steelax.TypeForge.Tests.Stages;

/// <summary>A factory chain (<c>[TypeForgeBuilder(IsFactory = true)]</c>): the entry method is static,
/// so no builder instance is created and the stage structs carry only the stage values.</summary>
[TypeForgeBuilder(IsFactory = true)]
public partial struct FactoryBuilder
{
    enum StepNames
    {
        SetName,
        SetPriority,
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.SetName))]
    [StepWith(1, nameof(StepNames.SetPriority))]
    static string Build(
        [StepFor(0)] string name,
        [StepFor(1)] int priority)
    {
        return $"{name}:{priority}";
    }
}
