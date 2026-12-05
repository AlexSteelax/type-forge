using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class SkipChainBuilderTests
{
    private sealed class FinalFactory : IFactory<int, RestrictedStruct<int>, SecondRestrictedStruct<int>, ThirdRestrictedStruct<int>>;

    [Fact]
    public void WalkEveryStage_ExplicitGenerics()
    {
        // Walk each stage explicitly: every preset stage is still available through its
        // free-generic variant.
        var result = new SkipChainBuilder()
            .Level1<int, RestrictedStruct<int>>()
            .Level2<SecondRestrictedStruct<int>>()
            .Level3<ThirdRestrictedStruct<int>>()
            .Finish(new FinalFactory())
            .End(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void SkipFromFirst_DefaultsPreApplied()
    {
        // From the entry stage the generator folds the empty preset stages into a direct
        // transition to Finish with the remaining defaults pre-applied.
        var result = new SkipChainBuilder()
            .Level1<int, RestrictedStruct<int>>()
            .Finish(new FinalFactory())
            .End(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void SkipFromSecond_DefaultsPreApplied()
    {
        // Walk Level1 explicitly, then jump straight to Finish skipping Level2 and Level3.
        var result = new SkipChainBuilder()
            .Level1<int, RestrictedStruct<int>>()
            .Finish(new FinalFactory())
            .End(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }

    [Fact]
    public void SkipFromThird_LastDefaultPreApplied()
    {
        // Walk Level1 and Level2 explicitly, then jump straight to Finish skipping Level3.
        var result = new SkipChainBuilder()
            .Level1<int, RestrictedStruct<int>>()
            .Level2<SecondRestrictedStruct<int>>()
            .Finish(new FinalFactory())
            .End(new Fuse<int>(false), new CustomOptions());

        Assert.True(result.Created);
    }
}
