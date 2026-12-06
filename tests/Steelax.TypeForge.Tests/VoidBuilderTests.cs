using Xunit;

namespace Steelax.TypeForge.Tests;

public class VoidBuilderTests
{
    [Fact]
    public void VoidTerminal_CompilesAndRuns()
    {
        new VoidBuilder()
            .PickName("Siamese")
            .PickTemper(5)
            .Build("Murka");

        Assert.True(true);
    }
}
