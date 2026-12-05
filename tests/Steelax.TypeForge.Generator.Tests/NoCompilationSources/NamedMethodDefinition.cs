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
        [DoneWith("Accumulate")]
        static Fuse<(TKey, TValue)> Create<TValue, TKey>(
            Fuse<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Fuse<(TKey, TValue)>(true);
        }

        [ConstructFor(inherit = true)]
        static Fuse<(TKey, TValue, TWarm)> Execute<TValue, TKey, TWarm>(
            Fuse<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey, TValue, TWarm> warmFactory)
        {
            return new Fuse<(TKey, TValue, TWarm)>(true);
        }
    }
}
