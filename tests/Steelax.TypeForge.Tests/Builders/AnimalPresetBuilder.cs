using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     Three <c>[ConstructFor(inherit = true)]</c> paths, each introducing its own terminal generic
///     (<c>[Preset(typeof(...))]</c>) and a matching terminal argument of that generic type. The
///     generics differ by name (<c>TCat</c>, <c>TDog</c>, <c>TRat</c>) but all close to the same preset
///     type, so every path yields a terminal with both a free-generic flavour and a preset-applied
///     flavour.
/// </summary>
[TypeForgeBuilder]
public partial struct AnimalPresetBuilder
{
    enum StepNames
    {
        PartitionBy
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PartitionBy))]
    static Fuse<(TKey, TValue)> Build<TValue, TKey>(
        Fuse<TValue> left,
        [StepFor(0)] MapSelector<TValue, TKey> keySelector,
        CustomOptions options)
    {
        return new Fuse<(TKey, TValue)>(true);
    }

    [ConstructFor(inherit = true)]
    static Fuse<(TKey, TValue, TCat)> AsCat<TValue, TKey, [Preset(typeof(RestrictedStruct<>))] TCat>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        CustomOptions options,
        IFactory<TKey, TValue, TCat> catFactory)
        where TCat : struct, IRestrictedStruct<TKey>
    {
        return new Fuse<(TKey, TValue, TCat)>(true);
    }

    [ConstructFor(inherit = true)]
    static Fuse<(TKey, TValue, TDog)> AsDog<TValue, TKey, [Preset(typeof(RestrictedStruct<>))] TDog>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        CustomOptions options,
        IFactory<TKey, TValue, TDog> dogFactory)
        where TDog : struct, IRestrictedStruct<TKey>
    {
        return new Fuse<(TKey, TValue, TDog)>(true);
    }

    [ConstructFor(inherit = true)]
    static Fuse<(TKey, TValue, TRat)> AsRat<TValue, TKey, [Preset(typeof(RestrictedStruct<>))] TRat>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        CustomOptions options,
        IFactory<TKey, TValue, TRat> ratFactory)
        where TRat : struct, IRestrictedStruct<TKey>
    {
        return new Fuse<(TKey, TValue, TRat)>(true);
    }
}
