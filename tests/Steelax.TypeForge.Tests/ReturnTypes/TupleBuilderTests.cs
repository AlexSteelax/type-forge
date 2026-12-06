using Xunit;

namespace Steelax.TypeForge.Tests.ReturnTypes;

public class TupleBuilderTests
{
    [Fact]
    public void TupleTerminal_ForwardsTuple()
    {
        var (x, y) = new TupleBuilder().Build();

        Assert.Equal(1, x);
        Assert.Equal(2, y);
    }
}
