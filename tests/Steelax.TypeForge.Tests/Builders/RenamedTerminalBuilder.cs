using Steelax.TypeForge;
using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     The inherited path ends under its own method name (<c>AccumulateWarm</c>), the primary under the
///     derived <c>Build</c> name. No extension happens — both terminals live on the same last stage.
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

    static Fuse<(TKey, TValue, TWarm)> AccumulateWarm<TKey, TValue, TWarm>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        IFactory<TKey, TValue> pairFactory,
        IFactory<TKey, TValue, TWarm> warmFactory,
        CustomOptions options)
    {
        return new Fuse<(TKey, TValue, TWarm)>(true);
    }
}
