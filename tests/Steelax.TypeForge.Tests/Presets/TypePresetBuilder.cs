using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Presets;

/// <summary>
///     Type-based preset resolution (<c>[Preset(typeof(...))]</c>), as opposed to the string-reference
///     targets used elsewhere: two hasher generics and no arguments, both closed to
///     <c>RestrictedStruct&lt;int&gt;</c>. <c>THasher2</c> is introduced by an explicit
///     <c>[StepFor(0)]</c> stage, <c>THasher1</c> by the terminal build stage, so each step is
///     available with the generic free or the preset type pre-applied.
/// </summary>
[TypeForgeBuilder]
public partial struct TypePresetBuilder
{
    enum StepNames
    {
        Warm
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.Warm))]
    static Context<(THasher2, THasher1)> Build<
        [StepFor(0), Preset(typeof(RestrictedStruct<>))] THasher2,
        [Preset(typeof(RestrictedStruct<>))] THasher1>()
        where THasher1 : struct, IRestrictedStruct<int>
        where THasher2 : struct, IRestrictedStruct<int>
    {
        return new Context<(THasher2, THasher1)>(true);
    }
}
