using Steelax.TypeForge;
using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     The trailing "undefined" terminal stage is renamed per-method with <c>[DoneWith]</c> on the
///     inherited path: the primary keeps the derived <c>LeftOptions</c>, the inheritor's terminal is
///     <c>AccumulateWarm</c>. No extension happens — both terminals live on the same last stage.
/// </summary>
[TypeForgeBuilder]
public partial struct RenamedTerminalBuilder
{
    enum StepNames
    {
        PartitionBy,
        Accumulate
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PartitionBy))]
    [StepWith(1, nameof(StepNames.Accumulate))]
    static Fuse<(TKey, TValue)> Build<TKey, TValue>(
        Fuse<TValue> left,
        [StepFor(0)] MapSelector<TValue, TKey> keySelector,
        [StepFor(1)] IFactory<TKey, TValue> pairFactory,
        CustomOptions options)
    {
        return new Fuse<(TKey, TValue)>(true);
    }

    [ConstructFor(inherit = true)]
    [DoneWith("AccumulateWarm")]
    static Fuse<(TKey, TValue, TWarm)> Build<TKey, TValue, TWarm>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        IFactory<TKey, TValue> pairFactory,
        IFactory<TKey, TValue, TWarm> warmFactory,
        CustomOptions options)
    {
        return new Fuse<(TKey, TValue, TWarm)>(true);
    }
}
