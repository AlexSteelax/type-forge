namespace Steelax.TypeForge.Tests.Pattern;

/// <summary>
///     The builder is the DTO itself: properties keep private setters, and the generated chain fills
///     them through the void <c>Configure</c> terminal invoked on the carried instance. The terminal
///     is an argument-less separate stage — every <c>[StepFor]</c> parameter stays a real step.
/// </summary>
[TypeForgeBuilder]
public partial class OptionsDto
{
    public string Name { get; private set; } = "";
    public int Priority { get; private set; }

    [ConstructFor]
    [StepWith(0, "SetName")]
    [StepWith(1, "SetPriority")]
    void Configure([StepFor(0)] string name, [StepFor(1)] int priority)
    {
        Name = name;
        Priority = priority;
    }
}
