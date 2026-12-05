using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     A builder with two generics introduced without <c>[StepFor]</c>: both are picked up by their first
///     mention in the stage parameter types. One of them (<c>THasher</c>) carries <c>[TypePreset]</c>, so the
///     transition into the stage is available in two flavours — with both generics free, or with only the
///     free one while the preset is pre-applied.
/// </summary>
[TypeForgeBuilder]
public partial struct DualPresetBuilder
{
    enum StepNames
    {
        Warm,
        Sink
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.Warm))]
    [StepWith(1, nameof(StepNames.Sink))]
    static Fuse<(TValue, TKey, THasher)> Build<TValue, TKey, [TypePreset(typeof(RestrictedStruct<>))] THasher>(
        Fuse<TValue> left,
        CustomOptions options,
        [StepFor(0)] IFactory<TKey, THasher> warmFactory,
        [StepFor(1)] IFactory<TKey, TValue, THasher> sinkFactory)
        where THasher : struct, IRestrictedStruct<TKey>
    {
        return new Fuse<(TValue, TKey, THasher)>(true);
    }
}