namespace Steelax.TypeForge.Tests.Defaults;

/// <summary>
///     One explicit stage plus the terminal: arguments are distributed across the step and the
///     terminal, and default values are copied verbatim onto the generated stage and terminal
///     methods, so callers can omit them. The <c>Internal</c> service prefix is stripped from the
///     public terminal name.
/// </summary>
[TypeForgeBuilder]
public partial struct DefaultValuesBuilder
{
    [ConstructFor]
    [StepWith(0, "PickName")]
    static int InternalBuild(
        string nickname = "Anonymous",
        [StepFor(0)] string breed = "Mixed",
        [StepFor(0)] int temperament = 5)
    {
        return HashCode.Combine(nickname, breed, temperament);
    }
}
