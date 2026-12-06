using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class FactoryPresetBuilderTests
{
    private readonly record struct ExplicitHasher : IRestrictedStruct<int>;
    private sealed class WarmFactory : IFactory<int, RestrictedStruct<int>>;
    private sealed class WarmFactoryExplicit : IFactory<int, ExplicitHasher>;
    private sealed class SinkFactory : IFactory<int, int, RestrictedStruct<int>>;
    private sealed class SinkFactoryExplicit : IFactory<int, int, ExplicitHasher>;

    [Fact]
    public void FactoryReturnType_ClosesGeneric_PresetFlavour()
    {
        var result = new FactoryPresetBuilder()
            .Warm<int>(new WarmFactory())
            .Sink<int>(new SinkFactory())
            .Build(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void FreeFlavour_AcceptsExplicitGeneric()
    {
        var result = new FactoryPresetBuilder()
            .Warm<int, ExplicitHasher>(new WarmFactoryExplicit())
            .Sink<int>(new SinkFactoryExplicit())
            .Build(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }
}
