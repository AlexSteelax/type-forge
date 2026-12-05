using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     Minimal builder with no <c>[StepWith]</c> names and no explicit orders: the whole chain is a
///     single terminal build stage emitted directly on the struct.
/// </summary>
[TypeForgeBuilder]
public partial struct DefaultNameBuilder
{
    [ConstructFor]
    static Fuse<(TValue, TKey)> Build<TValue, TKey>(
        Fuse<TValue> left,
        CustomOptions options,
        MapSelector<TValue, TKey> keySelector)
    {
        return new Fuse<(TValue, TKey)>(true);
    }
}