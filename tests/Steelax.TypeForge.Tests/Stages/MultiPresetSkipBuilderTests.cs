using Xunit;

namespace Steelax.TypeForge.Tests.Stages;

public class MultiPresetSkipBuilderTests
{
    [Fact]
    public void WalkEveryStage_ExplicitValues()
    {
        var result = new MultiPresetSkipBuilder()
            .WithMetadata("hw")
            .WithAliases(["avc"])
            .WithHardware(true)
            .WithMaxJobs(2)
            .Finish(7)
            .Build();

        Assert.Equal("hw:avc:True:2:7", result);
    }

    [Fact]
    public void SkipAllDefaults_LandsOnNextUsefulStage()
    {
        var result = new MultiPresetSkipBuilder()
            .WithMetadata("hw")
            .Finish(7)
            .Build();

        Assert.Equal("hw::False:-1:7", result);
    }

    [Fact]
    public void SkipToHardware_ThenContinue()
    {
        // Jumping to WithHardware skips WithAliases (empty default applied) and performs the
        // hardware transition itself; WithMaxJobs is skipped by the jump to Finish.
        var result = new MultiPresetSkipBuilder()
            .WithMetadata("hw")
            .WithHardware(true)
            .Finish(7)
            .Build();

        Assert.Equal("hw::True:-1:7", result);
    }

    [Fact]
    public void SkipToMaxJobs_ThenContinue()
    {
        var result = new MultiPresetSkipBuilder()
            .WithMetadata("hw")
            .WithMaxJobs(5)
            .Finish(7)
            .Build();

        Assert.Equal("hw::False:5:7", result);
    }

    [Fact]
    public void SkipToHardware_ThenWalkMaxJobs()
    {
        var result = new MultiPresetSkipBuilder()
            .WithMetadata("hw")
            .WithHardware(true)
            .WithMaxJobs(2)
            .Finish(7)
            .Build();

        Assert.Equal("hw::True:2:7", result);
    }
}
