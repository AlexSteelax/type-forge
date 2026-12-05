using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

[TypeForgeBuilder]
public partial struct PipelineBuilder
{
    enum StepNames
    {
        PartitionBy,
        Transform,
        Drain
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PartitionBy))]
    [StepWith(1, nameof(StepNames.Transform))]
    [StepWith(2, nameof(StepNames.Drain))]
    static Fuse<(TKey, TValue, TGroup, TWarm)> Build<TKey, TValue, TGroup, TWarm>(
        Fuse<TValue> left,
        [StepFor(0)] MapSelector<TValue, TKey> keySelector,
        CustomOptions options,
        [StepFor(1)] IFactory<TKey, TWarm> warmFactory,
        [StepFor(2)] IFactory<TKey, TValue, TGroup> drainFactory)
    {
        return new Fuse<(TKey, TValue, TGroup, TWarm)>(true);
    }

    // A second terminal path on the same three-stage chain: it declares every chain member and ends
    // at its own [DoneWith]-named terminal method.
    [ConstructFor(inherit = true)]
    [DoneWith("Drained")]
    static Fuse<(TKey, TValue, TWarm)> Build<TKey, TValue, TGroup, TWarm>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        CustomOptions options,
        IFactory<TKey, TWarm> warmFactory,
        IFactory<TKey, TValue, TGroup> drainFactory,
        IFactory<TKey, TValue, TWarm> warmAccumulatorFactory)
    {
        return new Fuse<(TKey, TValue, TWarm)>(true);
    }
}