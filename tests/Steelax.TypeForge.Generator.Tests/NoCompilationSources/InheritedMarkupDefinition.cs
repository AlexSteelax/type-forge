using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // A [ConstructFor] method intended as an alternative terminal that nevertheless carries stage
    // markup of its own — [StepWith] on the method and [StepFor] on a parameter. Markup makes it a
    // chain-defining method, so with the primary present the generator must emit TFG0003 (error).
    [TypeForgeBuilder]
    public partial struct InheritedMarkupBuilder
    {
        [ConstructFor]
        [StepWith(0, "Warm")]
        static Context<(TValue, TKey)> Build<TValue, TKey>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Context<(TValue, TKey)>(true);
        }

        [ConstructFor]
        [StepWith(0, "Warm")]
        static Context<(TValue, TKey, TWarm)> Build<TValue, TKey, [Preset(typeof(RestrictedStruct<>))] TWarm>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey, TValue, TWarm> warmFactory)
            where TWarm : struct, IRestrictedStruct<TKey>
        {
            return new Context<(TValue, TKey, TWarm)>(true);
        }
    }
}
