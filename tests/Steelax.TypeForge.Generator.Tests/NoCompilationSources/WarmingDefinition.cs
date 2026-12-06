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
        static Context<(TKey, TValue, TGroup, TWarm)> Build<TKey, TValue, TGroup, TWarm, [StepFor(1), Preset(typeof(RestrictedStruct<>))] THasher>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            [StepFor(2)] IFactory<TKey> policy,
            [StepFor(2)] IFactory<TKey, TWarm> jobFactory,
            [StepFor(3)] IFactory<TKey, TValue, TGroup> accumulatorFactory)
            where THasher : struct, IRestrictedStruct<TKey>
        {
            return new Context<(TKey, TValue, TGroup, TWarm)>(true);
        }

        // A second terminal path that reuses the same stage chain.
        [ConstructFor(inherit = true)]
        static Context<(TKey, TValue, TWarm)> BuildWarm<TKey, TValue, TGroup, TWarm, THasher>(
            Context<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey> policy,
            IFactory<TKey, TWarm> jobFactory,
            IFactory<TKey, TValue, TGroup> accumulatorFactory)
            where THasher : struct, IRestrictedStruct<TKey>
        {
            return new Context<(TKey, TValue, TWarm)>(true);
        }
    }
}
