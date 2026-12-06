using Xunit;

namespace Steelax.TypeForge.Tests;

public class AsyncPetBuilderTests
{
    [Fact]
    public async Task AssembleCat_ReturnsTask()
    {
        var cat = await new AsyncPetBuilder()
            .PickName("Siamese")
            .PickTemper(5)
            .AsCat("Murka");

        Assert.False(cat.IsTailDocked);
        Assert.Equal("Murka", cat.Nickname);
    }

    [Fact]
    public async Task AssembleDog_ReturnsTask()
    {
        var dog = await new AsyncPetBuilder()
            .PickName("Doberman")
            .PickTemper(8)
            .AsDog("Rex", true);

        Assert.True(dog.IsTailDocked);
        Assert.Equal("Rex", dog.Nickname);
    }
}
