using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // [StepWith] is forbidden on inherited methods entirely (naming is done via [SealWith]/[DoneWith]).
    // The generator must emit TFG0004 (error).
    [TypeForgeBuilder]
    public partial struct InvalidTerminalNameOverrideBuilder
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
        [StepWith(0, "RenamedStage")]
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
