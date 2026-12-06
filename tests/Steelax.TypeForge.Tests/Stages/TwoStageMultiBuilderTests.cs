using Xunit;

namespace Steelax.TypeForge.Tests.Stages;

public class TwoStageMultiBuilderTests
{
    [Fact]
    public void PrimaryTerminal_TakesNoOwnArguments()
    {
        var pet = new TwoStageMultiBuilder()
            .PickName("Siamese")
            .PickTemper(5)
            .Build("Murka");

        Assert.Equal("Murka", pet.Nickname);
        Assert.False(pet.IsTailDocked);
    }

    [Fact]
    public void InheritedTerminal_OwnArgument()
    {
        var pet = new TwoStageMultiBuilder()
            .PickName("Doberman")
            .PickTemper(8)
            .Build("Rex", true);

        Assert.True(pet.IsTailDocked);
    }

    [Fact]
    public void InheritedTerminal_OwnFreeGeneric()
    {
        var pet = new TwoStageMultiBuilder()
            .PickName("Siamese")
            .PickTemper(5)
            .Build<string>("Cluck", "x");

        Assert.True(pet.IsTailDocked);
    }
}
