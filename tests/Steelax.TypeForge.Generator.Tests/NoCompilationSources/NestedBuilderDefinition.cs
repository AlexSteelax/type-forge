using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    public static partial class SpoolerContainer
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
                return (default, default);
            }
        }
    }

    public partial class GenericHost<TContext> where TContext : class
    {
        [TypeForgeBuilder]
        public partial struct SimpleBuilder
        {
            [ConstructFor]
            static int InternalBuild() => 42;
        }
    }

    // Same-named generic hosts of different arity with same-named nested builders: the hint name must
    // stay unique by suffixing every generic type in the path, not just the builder.
    public partial class CollisionHost<T1>
    {
        [TypeForgeBuilder]
        public partial struct ReusedBuilder
        {
            [ConstructFor]
            static int InternalBuild() => 1;
        }
    }

    public partial class CollisionHost<T1, T2>
    {
        [TypeForgeBuilder]
        public partial struct ReusedBuilder
        {
            [ConstructFor]
            static int InternalBuild() => 2;
        }
    }
}
