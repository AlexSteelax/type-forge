using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests.Stages;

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
            .End();

        Assert.True(result.Created);
    }

    [Fact]
    public void Level1PresetVariant_PreAppliesFirstType()
    {
        // The preset flavour of Level1 closes TA to RestrictedStruct<int>.
        var result = new SkipChainBuilder()
            .Level1<int>()
            .Finish(new FinalFactory())
            .End();

        Assert.True(result.Created);
    }

    [Fact]
    public void SkipAfterFirst_DefaultsPreApplied()
    {
        // From the first stage the generator folds the remaining empty preset stages into a
        // direct transition to Finish with the remaining defaults pre-applied.
        var result = new SkipChainBuilder()
            .Level1<int, RestrictedStruct<int>>()
            .Finish(new FinalFactory())
            .End();

        Assert.True(result.Created);
    }

    [Fact]
    public void SkipToLevel3_FromFirstStage()
    {
        // Skipping Level2 lands on Level3 with TB pre-applied; TC is still closed by the skip, so
        // everything stays resolved.
        var result = new SkipChainBuilder()
            .Level1<int, RestrictedStruct<int>>()
            .Level3()
            .Finish(new FinalFactory())
            .End();

        Assert.True(result.Created);
    }

    [Fact]
    public void SkipAfterSecond_DefaultsPreApplied()
    {
        // Walk Level1 and Level2 explicitly, then jump straight to Finish skipping Level3.
        var result = new SkipChainBuilder()
            .Level1<int, RestrictedStruct<int>>()
            .Level2<SecondRestrictedStruct<int>>()
            .Finish(new FinalFactory())
            .End();

        Assert.True(result.Created);
    }
}
