namespace Steelax.TypeForge.Tests.Stages;

/// <summary>A trailing array parameter without an explicit default is emitted as <c>params</c>, so
/// callers can pass it variadically.</summary>
[TypeForgeBuilder]
public partial struct ParamsArrayBuilder
{
    enum StepNames
    {
        SetTags
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.SetTags))]
    static string Build([StepFor(0)] string[] tags, string name)
    {
        return $"{name}:{string.Join(",", tags)}";
    }
}
