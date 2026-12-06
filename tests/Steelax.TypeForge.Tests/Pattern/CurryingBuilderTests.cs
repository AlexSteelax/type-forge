using Xunit;

namespace Steelax.TypeForge.Tests.Pattern;

public class CurryingBuilderTests
{
    [Fact]
    public void Apply_ReceivesAllFourAccumulatedGenerics()
    {
        var result = new CurryingBuilder()
            .Func1(() => 1)
            .Func2(x => x + 1)
            .Func3(x => x * 2)
            .Func4(x => x - 3)
            .Apply(static (a, b, c, d) => a + b + c + d);
        
        Assert.Equal(1 + 2 + 4 + 1, result);
    }
}
