using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     Two <c>[ConstructFor(inherit = true)]</c> paths whose signatures are identical to the
///     primary's — the only difference is the method name. Each path produces a terminal method on the
///     same last stage, named after its own method (<c>Build</c>, <c>AsCat</c>, <c>AsDog</c>).
/// </summary>
[TypeForgeBuilder]
public partial struct MultiInheritedBuilder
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
    static Fuse<(TKey, TValue)> AsCat<TValue, TKey>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        CustomOptions options)
    {
        return new Fuse<(TKey, TValue)>(true);
    }

    [ConstructFor(inherit = true)]
    static Fuse<(TKey, TValue)> AsDog<TValue, TKey>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        CustomOptions options)
    {
        return new Fuse<(TKey, TValue)>(true);
    }
}
