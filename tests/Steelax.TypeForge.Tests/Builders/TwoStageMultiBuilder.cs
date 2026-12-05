using Steelax.TypeForge;
using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     A two-stage chain with three terminal paths on the trailing "undefined" stage: the primary
///     consumes a group factory, the first inherited path adds its own pair factory, and the second
///     inherited path adds its own free generic.
/// </summary>
[TypeForgeBuilder]
public partial struct TwoStageMultiBuilder
{
    enum StepNames
    {
        PartitionBy,
        Accumulate
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PartitionBy))]
    [StepWith(1, nameof(StepNames.Accumulate))]
    static Fuse<(TKey, TValue, TGroup)> Build<TKey, TValue, TGroup>(
        Fuse<TValue> left,
        [StepFor(0)] MapSelector<TValue, TKey> keySelector,
        CustomOptions options,
        [StepFor(1)] IFactory<TKey, TValue, TGroup> groupFactory)
    {
        return new Fuse<(TKey, TValue, TGroup)>(true);
    }

    [ConstructFor(inherit = true)]
    static Fuse<(TKey, TValue)> Build<TKey, TValue, TGroup>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        CustomOptions options,
        IFactory<TKey, TValue, TGroup> groupFactory,
        IFactory<TKey, TValue> pairFactory)
    {
        return new Fuse<(TKey, TValue)>(true);
    }

    [ConstructFor(inherit = true)]
    static Fuse<(TKey, TValue, TWarm)> Build<TKey, TValue, TGroup, TWarm>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        CustomOptions options,
        IFactory<TKey, TValue, TGroup> groupFactory,
        IFactory<TWarm> warmModule)
    {
        return new Fuse<(TKey, TValue, TWarm)>(true);
    }
}
