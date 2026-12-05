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
        static Fuse<(TValue, TKey)> Build<TValue, TKey>(
            Fuse<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Fuse<(TValue, TKey)>(true);
        }

        [ConstructFor]
        static Fuse<(TValue, TKey, TWarm)> Build<TValue, TKey, TWarm>(
            Fuse<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey, TValue, TWarm> warmFactory)
        {
            return new Fuse<(TValue, TKey, TWarm)>(true);
        }
    }
}
