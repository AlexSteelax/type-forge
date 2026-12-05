using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     An alternative terminal path declared with <c>[ConstructFor(inherit = true)]</c>: it reuses the
///     primary stage chain but adds its own terminal generic with <c>[TypePreset]</c>, so the final
///     step is available both with a free generic and with the preset type pre-applied.
/// </summary>
[TypeForgeBuilder]
public partial struct InheritedPresetBuilder
{
    enum StepNames
    {
        PartitionBy,
        Accumulate
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PartitionBy))]
    [DoneWith(nameof(StepNames.Accumulate))]
    static Fuse<(TKey, TValue)> Build<TValue, TKey>(
        Fuse<TValue> left,
        [StepFor(0)] MapSelector<TValue, TKey> keySelector,
        CustomOptions options)
    {
        return new Fuse<(TKey, TValue)>(true);
    }

    [ConstructFor(inherit = true)]
    static Fuse<(TKey, TValue, TWarm)> Build<TValue, TKey, [TypePreset(typeof(RestrictedStruct<>))] TWarm>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        CustomOptions options,
        IFactory<TKey, TValue, TWarm> warmFactory)
        where TWarm : struct, IRestrictedStruct<TKey>
    {
        return new Fuse<(TKey, TValue, TWarm)>(true);
    }
}
