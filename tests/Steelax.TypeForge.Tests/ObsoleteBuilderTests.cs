using Xunit;

namespace Steelax.TypeForge.Tests;

public class ObsoleteBuilderTests
{
    [Fact]
    public void ObsoleteConstructFor_IsSuppressedInGeneratedCode()
    {
        var pet = new ObsoleteBuilder()
            .PickName("Siamese")
            .Build("Murka");

        Assert.Equal("Murka", pet.Nickname);
    }
}
