using Xunit;

namespace Steelax.TypeForge.Tests;

public class NullableValuesBuilderTests
{
    [Fact]
    public void NullDefaults_UsedWhenArgumentsOmitted()
    {
        var pet = new NullableValuesBuilder()
            .PickName()
            .PickTemper()
            .Build();

        Assert.Equal("Anonymous", pet.Nickname);
        Assert.Equal("Mixed", pet.Breed);
        Assert.Equal(0, pet.Temperament);
    }

    [Fact]
    public void ExplicitArguments_OverrideNullDefaults()
    {
        var pet = new NullableValuesBuilder()
            .PickName("Siamese")
            .PickTemper(7)
            .Build("Murka");

        Assert.Equal("Murka", pet.Nickname);
        Assert.Equal("Siamese", pet.Breed);
        Assert.Equal(7, pet.Temperament);
    }
}
