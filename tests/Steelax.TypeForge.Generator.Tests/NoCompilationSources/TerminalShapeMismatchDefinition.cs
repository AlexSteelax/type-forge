using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // Two inheritors seal the chain (via their [SealWith]) but declare different terminal arguments
    // (3-argument warm factory vs 4-argument cat factory) — the generator must emit TFG0006 (error).
    [TypeForgeBuilder]
    public partial struct TerminalShapeMismatchBuilder
    {
        [ConstructFor]
        [StepWith(0, "PartitionBy")]
        [StepWith(1, "Accumulate")]
        static Fuse<(TKey, TValue)> Build<TKey, TValue>(
            Fuse<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            [StepFor(1)] IFactory<TKey, TValue> pairFactory,
            CustomOptions options)
        {
            return new Fuse<(TKey, TValue)>(true);
        }

        [ConstructFor(inherit = true)]
        [SealWith("AsDog")]
        static Fuse<(TKey, TValue, TWarm)> Build<TKey, TValue, TWarm>(
            Fuse<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            IFactory<TKey, TValue> pairFactory,
            IFactory<TKey, TValue, TWarm> warmFactory,
            CustomOptions options)
        {
            return new Fuse<(TKey, TValue, TWarm)>(true);
        }

        [ConstructFor(inherit = true)]
        [SealWith("AsCat")]
        static Fuse<(TKey, TValue, TX)> Build<TValue, TKey, TX>(
            Fuse<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            IFactory<TKey, TValue> pairFactory,
            IFactory<TKey, TValue, TValue, TX> catFactory,
            CustomOptions options)
        {
            return new Fuse<(TKey, TValue, TX)>(true);
        }
    }
}
