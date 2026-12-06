using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // An inheritor must declare every [StepFor]-marked chain member exactly by name and type. Here the
    // keySelector parameter has a different type (MapSelector<TKey,TKey> instead of
    // MapSelector<TValue,TKey>) and the THasher generic a different constraint — TFG0006 (error).
    [TypeForgeBuilder]
    public partial struct ChainMemberMismatchBuilder
    {
        [ConstructFor]
        [StepWith(0, "PartitionBy")]
        [StepWith(1, "Accumulate")]
        static Fuse<(TKey, TValue)> Build<TKey, TValue, [StepFor(1), TypePreset(typeof(RestrictedStruct<>))] THasher>(
            Fuse<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
            where THasher : struct, IRestrictedStruct<TKey>
        {
            return new Fuse<(TKey, TValue)>(true);
        }

        [ConstructFor(inherit = true)]
        static Fuse<(TKey, TValue, TWarm)> Build<TKey, TValue, THasher, TWarm>(
            Fuse<TValue> left,
            MapSelector<TKey, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey, TValue, TWarm> warmFactory)
            where THasher : struct, ISecondRestrictedStruct<TKey>
        {
            return new Fuse<(TKey, TValue, TWarm)>(true);
        }
    }
}
