using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // The entry-stage generic TKeySelector is constrained by a type referencing TKey, which is only
    // introduced by the trailing terminal stage; THasher is constrained but referenced by no parameter.
    // The generator must still produce compilable, inferable code.
    [TypeForgeBuilder]
    public readonly ref partial struct WarmingBuilder<TValue>()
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
}
