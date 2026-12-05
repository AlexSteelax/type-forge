using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>A builder declared as a <c>record</c>.</summary>
[TypeForgeBuilder]
public partial record RecordBuilder(string context)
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