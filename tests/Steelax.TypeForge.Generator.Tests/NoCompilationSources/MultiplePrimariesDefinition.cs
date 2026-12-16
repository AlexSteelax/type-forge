using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // Two [ConstructFor] methods that both carry stage markup: the chain would have two sources of
    // truth. The generator must emit TFG0003 (error) for the second chain-defining method.
    [TypeForgeBuilder]
    public partial struct MultiplePrimariesBuilder
    {
        [ConstructFor]
        [StepWith(0, "PartitionBy")]
        static Context<(TValue, TKey)> Build<TValue, TKey>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Context<(TValue, TKey)>(true);
        }

        [ConstructFor]
        [StepWith(0, "PartitionByWarm")]
        static Context<(TValue, TKey, TWarm)> Build<TValue, TKey, TWarm>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey, TValue, TWarm> warmFactory)
        {
            return new Context<(TValue, TKey, TWarm)>(true);
        }
    }
}
