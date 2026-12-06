using Xunit;

namespace Steelax.TypeForge.Tests;

public class PetBuilderTests
{
    [Fact]
    public void AssembleCat_NoDockedTail()
    {
        var cat = new PetBuilder()
            .PickName("Siamese")
            .PickTemper(5)
            .AsCat("Murka");

        Assert.False(cat.IsTailDocked);
        Assert.Equal("Murka", cat.Nickname);
    }

    [Fact]
    public void AssembleDog_DockedTailViaInheritedTerminal()
    {
        // Only dogs have their tails docked, so the dog path is the inherited terminal with its own
        // argument.
        var dog = new PetBuilder()
            .PickName("Doberman")
            .PickTemper(8)
            .AsDog("Rex", true);

        Assert.True(dog.IsTailDocked);
        Assert.Equal("Rex", dog.Nickname);
    }
}
