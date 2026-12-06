using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>A builder declared as a <c>ref struct</c>.</summary>
[TypeForgeBuilder]
public ref partial struct RefStructBuilder
{
    enum StepNames
    {
        PartitionBy,
        Accumulate
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PartitionBy))]

    Fuse<(TValue, TKey)> Accumulate<TValue, TKey>(
        Fuse<TValue> left,
        [StepFor(0)] MapSelector<TValue, TKey> keySelector,
        CustomOptions options)
    {
        return new Fuse<(TValue, TKey)>(true);
    }
}