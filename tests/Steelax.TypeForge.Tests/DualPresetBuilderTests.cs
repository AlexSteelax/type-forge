using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class DualPresetBuilderTests
{
    private readonly record struct ExplicitHasher : IRestrictedStruct<int>;
    private sealed class WarmFactory : IFactory<int, RestrictedStruct<int>>;
    private sealed class WarmFactoryExplicit : IFactory<int, ExplicitHasher>;
    private sealed class SinkFactory : IFactory<int, int, RestrictedStruct<int>>;
    private sealed class SinkFactoryExplicit : IFactory<int, int, ExplicitHasher>;

    [Fact]
    public void FirstStep_FreeGenericFlavour()
    {
        var result = new DualPresetBuilder()
            .Warm<int, ExplicitHasher>(new WarmFactoryExplicit())
            .Sink(new SinkFactoryExplicit())
            .LeftOptions(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void FirstStep_PresetFlavour()
    {
        var result = new DualPresetBuilder()
            .Warm<int>(new WarmFactory())
            .Sink(new SinkFactory())
            .LeftOptions(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }
}
