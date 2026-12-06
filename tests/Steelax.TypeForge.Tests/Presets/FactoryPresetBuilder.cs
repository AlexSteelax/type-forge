using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Presets;

/// <summary>
///     A <c>[Preset(name)]</c> string target on a generic parameter: the type is closed directly from
///     the named factory method's return type (<c>GetDefaultHasher()</c> closes <c>THasher</c>),
///     skipping the constraint-driven resolution of <c>[Preset(typeof(...))]</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct FactoryPresetBuilder
{
    private static RestrictedStruct<int> GetDefaultHasher() => default;

    enum StepNames
    {
        Warm,
        Sink
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.Warm))]
    [StepWith(1, nameof(StepNames.Sink))]
    static Context<THasher> Build<[Preset(nameof(GetDefaultHasher))] THasher>(
        [StepFor(0)] IFactory<int, THasher> warmFactory,
        [StepFor(1)] IFactory<THasher> sinkFactory)
        where THasher : struct, IRestrictedStruct<int>
    {
        return new Context<THasher>(true);
    }
}
