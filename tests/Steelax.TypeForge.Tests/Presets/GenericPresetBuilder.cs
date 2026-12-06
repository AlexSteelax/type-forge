using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Presets;

/// <summary>
///     Generic factory methods as <c>[Preset]</c> targets: the preset flavour invokes them with the
///     chain generic supplied explicitly (e.g. <c>GetDefaultKey&lt;TKey&gt;()</c>), both for static and
///     instance methods.
/// </summary>
[TypeForgeBuilder]
public partial struct GenericPresetBuilder
{
    private static TKey GetDefaultKey<TKey>() => default!;
    private TValue GetInstanceValue<TValue>() => default!;

    enum StepNames
    {
        PickKey,
        PickValue
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickKey))]
    [StepWith(1, nameof(StepNames.PickValue))]
    static Context<(TKey, TValue)> Build<TValue, TKey>(
        [StepFor(0), Preset(nameof(GetDefaultKey))] TKey key,
        [StepFor(1), Preset(nameof(GetInstanceValue))] TValue value)
    {
        return new Context<(TKey, TValue)>(true);
    }
}
