using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // The terminal build stage (order 2) carries no [StepFor] parameters of its own: it is the
    // legitimate empty "End" pattern and must NOT trigger TFG0001.
    [TypeForgeBuilder]
    public partial struct EndChainBuilder
    {
        enum StepNames { First, Second, End }

        [ConstructFor]
        [StepWith(0, nameof(StepNames.First))]
        [StepWith(1, nameof(StepNames.Second))]
    
        static Context<(TValue, TKey, TWarm)> End<TValue, TKey, TWarm>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            [StepFor(1)] IFactory<TKey, TWarm> warmFactory)
        {
            return new Context<(TValue, TKey, TWarm)>(true);
        }
    }
}
