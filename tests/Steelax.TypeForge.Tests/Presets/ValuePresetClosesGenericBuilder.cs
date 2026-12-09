namespace Steelax.TypeForge.Tests.Presets;

public sealed record Box<T>(T Value);

/// <summary>
///     A value preset on a parameter closes the generics its type mentions from the preset member's
///     type: <c>[Preset(nameof(DefaultBox))] Box&lt;T&gt; box</c> closes <c>T</c> to <c>string</c>,
///     so the generic itself must not carry its own <c>[Preset]</c> (that would be a collision,
///     TFG0014).
/// </summary>
[TypeForgeBuilder(IsFactory = true)]
public partial struct ValuePresetClosesGenericBuilder
{
    private static readonly Box<string> DefaultBox = new("x");

    enum StepNames
    {
        SetBox
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.SetBox))]
    static string Build<T>(
        [StepFor(0), Preset(nameof(DefaultBox))] Box<T> box,
        string name)
    {
        return $"{name}:{box.Value}";
    }
}
