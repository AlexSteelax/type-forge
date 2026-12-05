using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     The <c>[ConstructFor]</c> method names are arbitrary: the generator must locate the terminal
///     methods by attribute alone and emit invocations that use their actual names. The primary is
///     named <c>Create</c>, the inherited terminal <c>Execute</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct NamedMethodBuilder
{
    enum StepNames
    {
        PartitionBy,
        Accumulate
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PartitionBy))]
    [DoneWith(nameof(StepNames.Accumulate))]
    static Fuse<(TKey, TValue)> Create<TValue, TKey>(
        Fuse<TValue> left,
        [StepFor(0)] MapSelector<TValue, TKey> keySelector,
        CustomOptions options)
    {
        return new Fuse<(TKey, TValue)>(true);
    }

    [ConstructFor(inherit = true)]
    static Fuse<(TKey, TValue, TWarm)> Execute<TValue, TKey, TWarm>(
        Fuse<TValue> left,
        MapSelector<TValue, TKey> keySelector,
        CustomOptions options,
        IFactory<TKey, TValue, TWarm> warmFactory)
    {
        return new Fuse<(TKey, TValue, TWarm)>(true);
    }
}
