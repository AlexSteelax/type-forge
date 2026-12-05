using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // The chain is sealed: each method names its own strictly-empty terminal (Sealed / AsDog / AsCat),
    // and the inheritors' own arguments are supplied on the shared trailing "undefined" stage as
    // overloads of the same LeftOptions step.
    [TypeForgeBuilder]
    public partial struct HigherTerminalNameBuilder
    {
        [ConstructFor]
        [SealWith("Sealed")]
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
        static Fuse<(TKey, TValue, TWarm)> Build<TValue, TKey, TWarm>(
            Fuse<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            IFactory<TKey, TValue> pairFactory,
            IFactory<TKey, TValue, TWarm> warmFactory,
            CustomOptions options)
        {
            return new Fuse<(TKey, TValue, TWarm)>(true);
        }
    }
}
