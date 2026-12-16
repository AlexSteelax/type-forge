using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // A [StepWith] on a second [ConstructFor] method marks it as chain-defining too, so with the
    // primary present the generator must emit TFG0003 (error) — stage names cannot be re-declared.
    [TypeForgeBuilder]
    public partial struct InvalidTerminalNameOverrideBuilder
    {
        [ConstructFor]
        [StepWith(0, "PartitionBy")]
        [StepWith(1, "Accumulate")]
        static Context<(TKey, TValue)> Build<TKey, TValue>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            [StepFor(1)] IFactory<TKey, TValue> pairFactory,
            CustomOptions options)
        {
            return new Context<(TKey, TValue)>(true);
        }

        [ConstructFor]
        [StepWith(0, "RenamedStage")]
        static Context<(TKey, TValue, TWarm)> Build<TKey, TValue, TWarm>(
            Context<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            IFactory<TKey, TValue> pairFactory,
            IFactory<TKey, TValue, TWarm> warmFactory,
            CustomOptions options)
        {
            return new Context<(TKey, TValue, TWarm)>(true);
        }
    }
}
