namespace Steelax.TypeForge.Tests.Presets;

/// <summary>
///     A chain generic closed by <c>[Preset(nameof(T))]</c> to the builder's own type parameter T:
///     the generated terminal exposes <c>Call()</c> (T2 := T) and <c>Call&lt;T2&gt;()</c> (free).
/// </summary>
[TypeForgeBuilder]
public readonly partial struct SameBuilder<T>
{
    [ConstructFor]
    private void InternalCall<[Preset(nameof(T))] T2>()
    {
    }
}

/// <summary>
///     The same closure on a <c>[StepFor]</c>-introduced generic: the transition exposes
///     <c>SetValue()</c> (TValue := T) and <c>SetValue&lt;TValue&gt;()</c> (free).
/// </summary>
[TypeForgeBuilder]
public partial struct SameBuilderStepFor<T>
{
    [ConstructFor]
    [StepWith(0, "SetValue")]
    static string InternalBuild<[StepFor(0), Preset(nameof(T))] TValue>(
        [StepFor(0)] string key)
    {
        return key + ":" + typeof(TValue).Name;
    }
}
