using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // The empty terminal build stage ("End" pattern, TFG0001 must not fire) combined with an
    // inherited terminal: the primary's terminal is an argument-less End(), while the inheritor's
    // own new argument and generic (with [TypePreset]) land on the same last stage —
    // End<TWarm>(...) free + End(...) preset.
    [TypeForgeBuilder]
    public partial struct EndPresetMultiBuilder
    {
        [ConstructFor]
        [StepWith(0, "Warm")]
        [DoneWith("End")]
        static Fuse<(TKey, TValue, THasher)> Build<TValue, TKey, [StepFor(0), TypePreset(typeof(RestrictedStruct<>))] THasher>(
            Fuse<TValue> left,
            CustomOptions options,
            [StepFor(0)] IFactory<TKey, THasher> warmFactory)
            where THasher : struct, IRestrictedStruct<TKey>
        {
            return new Fuse<(TKey, TValue, THasher)>(true);
        }

        [ConstructFor(inherit = true)]
        static Fuse<(TKey, TValue, THasher, TWarm)> Build<TValue, TKey, THasher, [TypePreset(typeof(SecondRestrictedStruct<>))] TWarm>(
            Fuse<TValue> left,
            CustomOptions options,
            IFactory<TKey, THasher> warmFactory,
            IFactory<TKey, TValue, TWarm> warmAccumulatorFactory)
            where THasher : struct, IRestrictedStruct<TKey>
            where TWarm : struct, ISecondRestrictedStruct<TKey>
        {
            return new Fuse<(TKey, TValue, THasher, TWarm)>(true);
        }
    }
}
