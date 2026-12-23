using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Stages;

/// <summary>
///     The entry-stage generic <c>TKeySelector</c> is constrained by <c>IRestrictedStruct&lt;TKey&gt;</c>,
///     where <c>TKey</c> is only inferable from the trailing factory arguments. The generator must hoist
///     <c>TKey</c> into the entry stage so the constraint can be expressed, keeping the generated code
///     compilable.
/// </summary>
[TypeForgeBuilder]
public readonly ref partial struct ConstraintWarmingBuilder<TValue>()
{
    [ConstructFor]
    [StepWith(0, "PartitionBy")]
    void Accumulate<
        TKey,
        THasher,
        TGroup,
        TWarm,
        TKeySelector>(
        [StepFor(0)] TKeySelector keySelector,
        IFactory<TKey, TWarm> jobFactory,
        IFactory<TKey> policy,
        IFactory<TKey, TValue, TGroup> accumulatorFactory)
        where TKeySelector : struct, IRestrictedStruct<TKey>
        where THasher : struct, ISecondRestrictedStruct<TKey>
    {
    }
}
