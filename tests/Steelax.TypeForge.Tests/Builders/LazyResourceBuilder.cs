using Steelax.TypeForge;
using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

public sealed class HeavyResource;

/// <summary>
///     Heavy or resourceful objects are passed as factory delegates on their step and instantiated
///     only inside <c>Build</c> — after the (cheap) chain has completed, so a failing validation or a
///     never-executed terminal never pays for the expensive construction.
/// </summary>
[TypeForgeBuilder]
public partial struct LazyResourceBuilder
{
    enum StepNames
    {
        PartitionBy,
        Resource
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PartitionBy))]
    [StepWith(1, nameof(StepNames.Resource))]
    static Fuse<(TKey, TValue)> Build<TKey, TValue>(
        Fuse<TValue> left,
        [StepFor(0)] MapSelector<TValue, TKey> keySelector,
        [StepFor(1)] Func<HeavyResource> resourceFactory)
    {
        var resource = resourceFactory();
        return new Fuse<(TKey, TValue)>(resource is not null);
    }
}
