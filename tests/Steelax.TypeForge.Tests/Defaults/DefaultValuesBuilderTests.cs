using Xunit;

namespace Steelax.TypeForge.Tests.Defaults;

public class DefaultValuesBuilderTests
{
    [Fact]
    public void AllDefaults_UsedWhenArgumentsOmitted()
    {
        Assert.Equal(
            HashCode.Combine("Anonymous", "Mixed", 5),
            new DefaultValuesBuilder().PickName().Build());
    }

    [Fact]
    public void StepDefaults_OverriddenByExplicitStepArguments()
    {
        Assert.Equal(
            HashCode.Combine("Anonymous", "Siamese", 5),
            new DefaultValuesBuilder().PickName("Siamese").Build());
    }

    [Fact]
    public void ExplicitArguments_OverrideDefaults()
    {
        Assert.Equal(
            HashCode.Combine("Murka", "Siamese", 7),
            new DefaultValuesBuilder().PickName("Siamese", 7).Build("Murka"));
    }
}
