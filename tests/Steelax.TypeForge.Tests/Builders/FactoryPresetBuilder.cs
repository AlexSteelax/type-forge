using Steelax.TypeForge;
using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     A <c>[Preset(name)]</c> string target on a generic parameter: the type is closed directly from
///     the named factory method's return type (<c>GetDefaultHasher&lt;TKey&gt;()</c> closes
///     <c>THasher</c>), skipping the constraint-driven resolution of <c>[Preset(typeof(...))]</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct FactoryPresetBuilder
{
    private static RestrictedStruct<TKey> GetDefaultHasher<TKey>() => default;

    enum StepNames
    {
        Warm,
        Sink
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.Warm))]
    [StepWith(1, nameof(StepNames.Sink))]
    static Fuse<(TValue, TKey, THasher)> Build<TValue, TKey, [Preset(nameof(GetDefaultHasher))] THasher>(
        Fuse<TValue> left,
        CustomOptions options,
        [StepFor(0)] IFactory<TKey, THasher> warmFactory,
        [StepFor(1)] IFactory<TKey, TValue, THasher> sinkFactory)
        where THasher : struct, IRestrictedStruct<TKey>
    {
        return new Fuse<(TValue, TKey, THasher)>(true);
    }
}
