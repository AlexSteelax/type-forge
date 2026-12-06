using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // Two plain [ConstructFor] methods: the chain has no single source of truth.
    // The generator must emit TFG0003 (error) for the second primary.
    [TypeForgeBuilder]
    public partial struct MultiplePrimariesBuilder
    {
        [ConstructFor]
        static Context<(TValue, TKey)> Build<TValue, TKey>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Context<(TValue, TKey)>(true);
        }

        [ConstructFor]
        static Context<(TValue, TKey, TWarm)> Build<TValue, TKey, TWarm>(
            Context<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey, TValue, TWarm> warmFactory)
        {
            return new Context<(TValue, TKey, TWarm)>(true);
        }
    }
}
