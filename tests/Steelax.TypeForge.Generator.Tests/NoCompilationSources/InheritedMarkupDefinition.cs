using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // An inheritor must not carry stage markup of its own: [StepWith] on the method, [StepFor] on a
    // parameter or a generic, and [TypePreset] on a generic declared by the primary are all forbidden.
    // The generator must emit TFG0004 (error).
    [TypeForgeBuilder]
    public partial struct InheritedMarkupBuilder
    {
        [ConstructFor]
        [StepWith(0, "Warm")]
        static Fuse<(TValue, TKey)> Build<TValue, TKey>(
            Fuse<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Fuse<(TValue, TKey)>(true);
        }

        [ConstructFor(inherit = true)]
        [StepWith(0, "Warm")]
        static Fuse<(TValue, TKey, TWarm)> Build<TValue, TKey, [TypePreset(typeof(RestrictedStruct<>))] TWarm>(
            Fuse<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey, TValue, TWarm> warmFactory)
            where TWarm : struct, IRestrictedStruct<TKey>
        {
            return new Fuse<(TValue, TKey, TWarm)>(true);
        }
    }
}
