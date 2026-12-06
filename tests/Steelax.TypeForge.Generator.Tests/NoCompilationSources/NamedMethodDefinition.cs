using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // The [ConstructFor] method names are arbitrary: the generator locates terminal methods by
    // attribute alone and must emit invocations using their actual names (Create / Execute),
    // never a hard-coded "Build".
    [TypeForgeBuilder]
    public partial struct NamedMethodBuilder
    {
        [ConstructFor]
        [StepWith(0, "PartitionBy")]
    
        static Context<(TKey, TValue)> Create<TValue, TKey>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Context<(TKey, TValue)>(true);
        }

        [ConstructFor(inherit = true)]
        static Context<(TKey, TValue, TWarm)> Execute<TValue, TKey, TWarm>(
            Context<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey, TValue, TWarm> warmFactory)
        {
            return new Context<(TKey, TValue, TWarm)>(true);
        }
    }
}
