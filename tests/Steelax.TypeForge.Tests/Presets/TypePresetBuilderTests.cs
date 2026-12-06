using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests.Presets;

public class TypePresetBuilderTests
{
    private readonly record struct ExplicitHasher1 : IRestrictedStruct<int>;
    private readonly record struct ExplicitHasher2 : IRestrictedStruct<int>;

    [Fact]
    public void BothFree()
    {
        var result = new TypePresetBuilder()
            .Warm<ExplicitHasher2>()
            .Build<ExplicitHasher1>();

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void WarmPreset_TerminalFree()
    {
        var result = new TypePresetBuilder()
            .Warm()
            .Build<ExplicitHasher1>();

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void WarmFree_TerminalPreset()
    {
        var result = new TypePresetBuilder()
            .Warm<ExplicitHasher2>()
            .Build();

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void BothPreset()
    {
        var result = new TypePresetBuilder()
            .Warm()
            .Build();

        Assert.True((bool)result.Created);
    }
}
