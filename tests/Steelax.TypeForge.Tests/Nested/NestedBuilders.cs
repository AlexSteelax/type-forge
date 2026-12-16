using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Nested;

/// <summary>
///     A generic builder nested inside a static container: the generator must re-declare the
///     containing chain as partial and emit the builder's fluent chain inside it. The stage chain
///     references the builder's own generic parameters without re-declaring them.
/// </summary>
public static partial class AsyncSpoolerHost
{
    [TypeForgeBuilder]
    public partial struct AsyncSpooler<TValue, TKey>
    {
        enum StepNames { PartitionBy, Flush }

        [ConstructFor]
        [StepWith(0, nameof(StepNames.PartitionBy))]
        [StepWith(1, nameof(StepNames.Flush))]
        static (TValue, TKey) InternalBuild(
            [StepFor(0)] MapSelector<TValue, TKey> selector,
            [StepFor(1)] IFactory<TKey> factory)
        {
            _ = selector;
            _ = factory;
            return (default!, default!);
        }
    }
}

/// <summary>
///     A non-generic builder nested inside a generic class with a constraint: the generated partial
///     must reproduce the containing type's generic arity and constraint.
/// </summary>
public partial class GenericHost<TContext> where TContext : class
{
    [TypeForgeBuilder]
    public partial struct SimpleBuilder
    {
        [ConstructFor]
        static int InternalBuild() => 42;
    }
}
