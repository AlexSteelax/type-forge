using Xunit;

namespace Steelax.TypeForge.Tests.ReturnTypes;

public class VoidBuilderTests
{
    [Fact]
    public void VoidTerminal_CompilesAndRuns()
    {
        new VoidBuilder().Build();
    }
}
