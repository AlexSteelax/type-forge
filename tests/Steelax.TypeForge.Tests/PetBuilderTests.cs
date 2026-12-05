using Xunit;

namespace Steelax.TypeForge.Tests;

public class PetBuilderTests
{
    [Fact]
    public void AssembleCat_EmptySealedTerminal()
    {
        var cat = new PetBuilder()
            .PickName("Siamese")
            .PickTemper(5)
            .GiveTail("Murka")
            .AsCat();

        Assert.False(cat.IsTailDocked);
        Assert.Equal("Murka", cat.Nickname);
    }

    [Fact]
    public void AssembleDog_OwnArgumentOnTrailingStage()
    {
        // Only dogs have their tails docked, so the dog path supplies the extra argument on the
        // shared trailing stage.
        var dog = new PetBuilder()
            .PickName("Doberman")
            .PickTemper(8)
            .GiveTail("Rex", true)
            .AsDog();

        Assert.True(dog.IsTailDocked);
        Assert.Equal("Rex", dog.Nickname);
    }
}
