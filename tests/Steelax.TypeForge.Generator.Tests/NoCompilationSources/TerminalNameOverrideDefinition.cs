using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // An inherited method ends under its own terminal method name:
    // terminal method (the chain is not extended).
    [TypeForgeBuilder]
    public partial struct TerminalNameOverrideBuilder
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

        [ConstructFor(inherit = true)]
    
        static Context<(TKey, TValue, TWarm)> WarmAccumulate<TKey, TValue, TWarm>(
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
