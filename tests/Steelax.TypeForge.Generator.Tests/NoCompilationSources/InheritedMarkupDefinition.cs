using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // An inheritor must not carry stage markup of its own: [StepWith] on the method, [StepFor] on a
    // parameter or a generic, and [Preset] on a generic declared by the primary are all forbidden.
    // The generator must emit TFG0004 (error).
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

        [ConstructFor(inherit = true)]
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
