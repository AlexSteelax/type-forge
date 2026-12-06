using Xunit;

namespace Steelax.TypeForge.Tests;

public class DefaultValuesBuilderTests
{
    [Fact]
    public void AllDefaults_UsedWhenArgumentsOmitted()
    {
        var pet = new DefaultValuesBuilder()
            .PickName()
            .PickTemper()
            .Build();

        Assert.Equal("Anonymous", pet.Nickname);
        Assert.Equal("Mixed", pet.Breed);
        Assert.Equal(5, pet.Temperament);
    }

    [Fact]
    public void ExplicitArguments_OverrideDefaults()
    {
        var pet = new DefaultValuesBuilder()
            .PickName("Siamese")
            .PickTemper(7)
            .Build("Murka");

        Assert.Equal("Murka", pet.Nickname);
        Assert.Equal("Siamese", pet.Breed);
        Assert.Equal(7, pet.Temperament);
    }
}
