namespace Steelax.TypeForge.Tests.Pattern;

public interface IConfigurable
{
    string Name { get; set; }
    int Priority { get; set; }
}

public sealed class ConfigurableEntity : IConfigurable
{
    public string Name { get; set; } = null!;
    public int Priority { get; set; }
}

/// <summary>
///     The "mutating configurator" counterpart to a pure factory: an existing instance is carried as
///     the builder's context, the chain fills it step by step, and the terminal call returns the very
///     same instance — fully configured, because the chain makes skipping a step impossible.
/// </summary>
[TypeForgeBuilder]
public readonly partial struct InstanceConfiguratorBuilder<T>(T target) where T : class, IConfigurable
{
    [ConstructFor]
    [StepWith(0, "Name")]
    [StepWith(1, "Priority")]
    T Configure(
        [StepFor(0)] string name,
        [StepFor(1)] int priority)
    {
        target.Name = name;
        target.Priority = priority;
        return target;
    }
}
