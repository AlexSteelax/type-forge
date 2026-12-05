using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     Chain: three "useless" preset stages (<c>Level1</c>, <c>Level2</c>, <c>Level3</c> — no values, only
///     swapping in a default type) → <c>Finish</c> (a real value-carrying stage) → build. <c>TValue</c> is
///     introduced at the first stage (tagged <c>[StepFor(0)]</c>) so the preset constraints may reference it.
///     The generator must let a caller both walk every stage explicitly and skip straight to <c>Finish</c>
///     from any of the empty stages, pre-applying the remaining presets.
/// </summary>
[TypeForgeBuilder]
public partial struct SkipChainBuilder
{
    enum StepNames
    {
        Level1,
        Level2,
        Level3,
        Finish,
        End
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.Level1))]
    [StepWith(1, nameof(StepNames.Level2))]
    [StepWith(2, nameof(StepNames.Level3))]
    [StepWith(3, nameof(StepNames.Finish))]
    [DoneWith(nameof(StepNames.End))]
    static Fuse<(TValue, TA, TB, TC)> Build<
        [StepFor(0)] TValue,
        [StepFor(0), TypePreset(typeof(RestrictedStruct<>))] TA,
        [StepFor(1), TypePreset(typeof(SecondRestrictedStruct<>))] TB,
        [StepFor(2), TypePreset(typeof(ThirdRestrictedStruct<>))] TC>(
        Fuse<TValue> left,
        CustomOptions options,
        [StepFor(3)] IFactory<TValue, TA, TB, TC> finalFactory)
        where TA : struct, IRestrictedStruct<TValue>
        where TB : struct, ISecondRestrictedStruct<TValue>
        where TC : struct, IThirdRestrictedStruct<TValue>
    {
        return new Fuse<(TValue, TA, TB, TC)>(true);
    }
}
