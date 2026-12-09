namespace Steelax.TypeForge.Tests.Stages;

/// <summary>
///     Three consecutive fully-preset stages (<c>WithAliases</c>, <c>WithHardware</c>, <c>WithMaxJobs</c>)
///     followed by a real stage. The preset variant must be a matrix: from the first stage a caller can
///     jump straight to any of the preset stages (landing on the stage's own transition) or to the next
///     useful stage, carrying the skipped default values forward.
/// </summary>
[TypeForgeBuilder]
public partial struct MultiPresetSkipBuilder
{
    private static readonly IReadOnlyList<string> NoAliases = [];
    private static readonly bool NoHardware = false;
    private static readonly int? NoMaxJobs = null;

    enum StepNames
    {
        WithMetadata,
        WithAliases,
        WithHardware,
        WithMaxJobs,
        Finish
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.WithMetadata))]
    [StepWith(1, nameof(StepNames.WithAliases))]
    [StepWith(2, nameof(StepNames.WithHardware))]
    [StepWith(3, nameof(StepNames.WithMaxJobs))]
    [StepWith(4, nameof(StepNames.Finish))]
    static string Build(
        [StepFor(0)] string id,
        [StepFor(1), Preset(nameof(NoAliases))] IReadOnlyList<string> aliases,
        [StepFor(2), Preset(nameof(NoHardware))] bool hardware,
        [StepFor(3), Preset(nameof(NoMaxJobs))] int? maxJobs,
        [StepFor(4)] int result)
    {
        return $"{id}:{string.Join(",", aliases)}:{hardware}:{maxJobs ?? -1}:{result}";
    }
}
