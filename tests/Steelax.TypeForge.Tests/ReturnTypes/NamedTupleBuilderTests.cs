using Xunit;

namespace Steelax.TypeForge.Tests.ReturnTypes;

public class NamedTupleBuilderTests
{
    [Fact]
    public void NamedTupleTerminal_PreservesElementNames()
    {
        var result = new NamedTupleBuilder().Build();

        Assert.Equal(1, result.X);
        Assert.Equal(2, result.Y);
    }
}
