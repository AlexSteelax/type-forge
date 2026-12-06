using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests.Presets;

public class FactoryPresetBuilderTests
{
    private readonly record struct ExplicitHasher : IRestrictedStruct<int>;
    private sealed class WarmFactory : IFactory<int, RestrictedStruct<int>>;
    private sealed class WarmFactoryExplicit : IFactory<int, ExplicitHasher>;
    private sealed class SinkFactory : IFactory<RestrictedStruct<int>>;
    private sealed class SinkFactoryExplicit : IFactory<ExplicitHasher>;

    [Fact]
    public void FactoryReturnType_ClosesGeneric_PresetFlavour()
    {
        var result = new FactoryPresetBuilder()
            .Warm(new WarmFactory())
            .Sink(new SinkFactory())
            .Build();

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void FreeFlavour_AcceptsExplicitGeneric()
    {
        var result = new FactoryPresetBuilder()
            .Warm<ExplicitHasher>(new WarmFactoryExplicit())
            .Sink(new SinkFactoryExplicit())
            .Build();

        Assert.True((bool)result.Created);
    }
}
