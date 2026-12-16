using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // An alternative terminal (a [ConstructFor] method without stage markup) may introduce its own
    // generics with [Preset], but must not apply [Preset] to a generic the primary declares — that
    // generic's preset is owned by the chain. The generator must emit TFG0004 (error).
    [TypeForgeBuilder]
    public partial struct InheritedPresetOnPrimaryGenericBuilder
    {
        [ConstructFor]
        [StepWith(0, "PartitionBy")]
        static Context<(TKey, TValue)> Build<TValue, TKey>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Context<(TKey, TValue)>(true);
        }

        [ConstructFor]
        static Context<(TKey, TValue)> BuildWarm<TValue, [Preset(typeof(RestrictedStruct<>))] TKey>(
            Context<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey> warmFactory)
        {
            return new Context<(TKey, TValue)>(true);
        }
    }
}
