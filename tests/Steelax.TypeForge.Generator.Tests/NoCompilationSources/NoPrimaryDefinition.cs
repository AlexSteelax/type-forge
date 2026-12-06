using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // Every [ConstructFor] method is an inheritor: there is no plain [ConstructFor] method to define
    // the stage chain. The generator must emit TFG0002 (error).
    [TypeForgeBuilder]
    public partial struct NoPrimaryBuilder
    {
        [ConstructFor(inherit = true)]
        static Context<(TValue, TKey)> Build<TValue, TKey>(
            Context<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Context<(TValue, TKey)>(true);
        }

        [ConstructFor(inherit = true)]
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
