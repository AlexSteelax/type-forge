using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    [TypeForgeBuilder]
    public partial struct WarmingBuilder
    {
        enum StepNames { PartitionBy, WithHasher, Prefetch, Accumulate }

        [ConstructFor]
        [StepWith(0, nameof(StepNames.PartitionBy))]
        [StepWith(1, nameof(StepNames.WithHasher))]
        [StepWith(2, nameof(StepNames.Prefetch))]
        [StepWith(3, nameof(StepNames.Accumulate))]
        static Fuse<(TKey, TValue, TGroup, TWarm)> Build<TKey, TValue, TGroup, TWarm, [StepFor(1), TypePreset(typeof(RestrictedStruct<>))] THasher>(
            Fuse<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            [StepFor(2)] IFactory<TKey> policy,
            [StepFor(2)] IFactory<TKey, TWarm> jobFactory,
            [StepFor(3)] IFactory<TKey, TValue, TGroup> accumulatorFactory)
            where THasher : struct, IRestrictedStruct<TKey>
        {
            return new Fuse<(TKey, TValue, TGroup, TWarm)>(true);
        }

        // A second terminal path that reuses the same stage chain.
        [ConstructFor(inherit = true)]
        static Fuse<(TKey, TValue, TWarm)> BuildWarm<TKey, TValue, TGroup, TWarm, THasher>(
            Fuse<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey> policy,
            IFactory<TKey, TWarm> jobFactory,
            IFactory<TKey, TValue, TGroup> accumulatorFactory)
            where THasher : struct, IRestrictedStruct<TKey>
        {
            return new Fuse<(TKey, TValue, TWarm)>(true);
        }
    }
}
