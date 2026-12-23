using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests.Stages;

public class ConstraintWarmingBuilderTests
{
    [Fact]
    public void ConstraintReferencingLaterGeneric_IsCallableWithHoistedKey()
    {
        // TKey is referenced only by TKeySelector's constraint, so the generated entry hoists it and
        // the caller supplies it explicitly alongside the mapper; the terminal then takes the factory
        // arguments and the not-inferable THasher.
        new ConstraintWarmingBuilder<string>()
            .PartitionBy<RestrictedStruct<int>, int>(new RestrictedStruct<int>())
            .Accumulate<SecondRestrictedStruct<int>, double, bool>(
                new JobFactory(),
                new Policy(),
                new AccumulatorFactory());
    }
}

public sealed class JobFactory : IFactory<int, bool>;

public sealed class Policy : IFactory<int>;

public sealed class AccumulatorFactory : IFactory<int, string, double>;
