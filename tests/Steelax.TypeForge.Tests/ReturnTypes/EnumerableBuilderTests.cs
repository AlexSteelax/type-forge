using Xunit;

namespace Steelax.TypeForge.Tests.ReturnTypes;

public class EnumerableBuilderTests
{
    [Fact]
    public void EnumerableTerminal_IsDeferred()
    {
        Assert.Equal(new[] { 1, 2, 3 }, new EnumerableBuilder().Build());
    }
}
