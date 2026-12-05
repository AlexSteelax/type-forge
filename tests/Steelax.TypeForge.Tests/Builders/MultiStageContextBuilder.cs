using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     A multi-stage builder that carries its own state (<c>context</c>) and uses an instance
///     <c>[ConstructFor]</c> method: the builder instance must be threaded through every stage struct
///     so the terminal call can invoke <c>_builder.Build(...)</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct MultiStageContextBuilder<T>(T context)
{
    enum StepNames
    {
        PartitionBy,
        Accumulate
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PartitionBy))]
    [DoneWith(nameof(StepNames.Accumulate))]
    Fuse<(TValue, TKey)> Build<TValue, TKey>(
        Fuse<TValue> left,
        [StepFor(0)] MapSelector<TValue, TKey> keySelector,
        CustomOptions options)
    {
        _ = context;
        return new Fuse<(TValue, TKey)>(true);
    }
}