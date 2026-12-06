using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // A typeof(...) target cannot provide a value for a parameter — it only closes a generic
    // parameter. Putting [Preset(typeof(...))] on a [StepFor] parameter is TFG0009 (error).
    [TypeForgeBuilder]
    public partial struct PresetTypeOnParameterBuilder
    {
        [ConstructFor]
        [StepWith(0, "Warm")]
        static Context<(TKey, THasher)> Build<TKey, [StepFor(0), Preset(typeof(RestrictedStruct<>))] THasher>(
            Context<TKey> left,
            [StepFor(0), Preset(typeof(RestrictedStruct<>))] IFactory<TKey, THasher> warmFactory)
            where THasher : struct, IRestrictedStruct<TKey>
        {
            return new Context<(TKey, THasher)>(true);
        }
    }
}
