using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests.Inheritance;

public class PolymorphicBuilderTests
{
    [Fact]
    public void CatPath_ReturnsCat()
    {
        var cat = new PolymorphicBuilder()
            .PickName("Siamese")
            .PickTemper(5)
            .AsCat("Murka");

        Assert.IsType<Cat>(cat);
        Assert.Equal((string?)"Murka", (string?)cat.Nickname);
        Assert.Equal(5, cat.Temperament);
    }

    [Fact]
    public void DogPath_ReturnsDogWithOwnArgument()
    {
        // Only dogs have their tails docked, so the dog path is the inherited terminal with its own
        // argument and a different return type.
        var dog = new PolymorphicBuilder()
            .PickName("Doberman")
            .PickTemper(8)
            .AsDog("Rex", true);

        Assert.IsType<Dog>(dog);
        Assert.True((bool)dog.IsTailDocked);
        Assert.Equal((string?)"Rex", (string?)dog.Nickname);
    }
}
