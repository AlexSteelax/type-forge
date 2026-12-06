using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests.Inheritance;

public class MultipleTerminalsBuilderTests
{
    [Fact]
    public void PrimaryPath_ReturnsAnimalBase()
    {
        var animal = new MultipleTerminalsBuilder()
            .PickName("Siamese")
            .Build("Murka");

        var cat = Assert.IsType<Cat>(animal);
        Assert.Equal(5, cat.Temperament);
    }

    [Fact]
    public void CatPath_ReturnsCat()
    {
        var cat = new MultipleTerminalsBuilder()
            .PickName("Siamese")
            .AsCat("Murchik");

        Assert.IsType<Cat>(cat);
        Assert.Equal(3, cat.Temperament);
    }

    [Fact]
    public void DogPath_ReturnsDogWithDockedTail()
    {
        var dog = new MultipleTerminalsBuilder()
            .PickName("Siamese")
            .AsDog("Rex");

        Assert.IsType<Dog>(dog);
        Assert.True((bool)dog.IsTailDocked);
        Assert.Equal(4, dog.Temperament);
    }

    [Fact]
    public void RatPath_ReturnsRat()
    {
        var rat = new MultipleTerminalsBuilder()
            .PickName("Siamese")
            .AsRat("Squeak");

        Assert.IsType<Rat>(rat);
        Assert.Equal(6, rat.Temperament);
    }

    [Fact]
    public void ChickenPath_ReturnsChicken()
    {
        var chicken = new MultipleTerminalsBuilder()
            .PickName("Siamese")
            .AsChicken("Cluck");

        Assert.IsType<Chicken>(chicken);
        Assert.Equal(2, chicken.Temperament);
    }
}
