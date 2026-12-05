using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // An inheritor may introduce its own terminal generic with [TypePreset]: the generated terminal
    // stage must expose both a free-generic flavour and a pre-applied preset flavour, and TFG0004
    // must not fire (the generic is not declared by the primary).
    [TypeForgeBuilder]
    public partial struct InheritedPresetTerminalBuilder
    {
        [ConstructFor]
        [StepWith(0, "PartitionBy")]
        [DoneWith("Accumulate")]
        static Fuse<(TKey, TValue)> Build<TValue, TKey>(
            Fuse<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Fuse<(TKey, TValue)>(true);
        }

        [ConstructFor(inherit = true)]
        static Fuse<(TKey, TValue, TWarm)> Build<TValue, TKey, [TypePreset(typeof(RestrictedStruct<>))] TWarm>(
            Fuse<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey, TValue, TWarm> warmFactory)
            where TWarm : struct, IRestrictedStruct<TKey>
        {
            return new Fuse<(TKey, TValue, TWarm)>(true);
        }
    }
}
