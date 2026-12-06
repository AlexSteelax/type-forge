using Xunit;

namespace Steelax.TypeForge.Tests.Defaults;

public class NullableValuesBuilderTests
{
    [Fact]
    public void NullDefaults_UsedWhenArgumentsOmitted()
    {
        Assert.Equal(
            HashCode.Combine("Anonymous", "Mixed", 0),
            new NullableValuesBuilder().PickName().Build());
    }

    [Fact]
    public void StepDefaults_OverriddenByExplicitStepArguments()
    {
        Assert.Equal(
            HashCode.Combine("Anonymous", "Siamese", 0),
            new NullableValuesBuilder().PickName("Siamese").Build());
    }

    [Fact]
    public void ExplicitArguments_OverrideNullDefaults()
    {
        Assert.Equal(
            HashCode.Combine("Murka", "Siamese", 7),
            new NullableValuesBuilder().PickName("Siamese", 7).Build("Murka"));
    }
}
