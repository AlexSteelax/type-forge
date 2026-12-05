using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // Renaming the trailing terminal stage with [DoneWith] on an inheritor: the primary has no
    // [SealWith], so the inheritor may rename its own terminal method (the chain is not extended).
    [TypeForgeBuilder]
    public partial struct TerminalNameOverrideBuilder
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
        [DoneWith("WarmAccumulate")]
        static Fuse<(TKey, TValue, TWarm)> Build<TKey, TValue, TWarm>(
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
