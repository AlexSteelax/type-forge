using Xunit;

namespace Steelax.TypeForge.Tests.Pattern;

public class BoxBuilderTests
{
    [Fact]
    public void Build_MaterializesBoxWithAllFourGenerics()
    {
        var box = new BoxBuilder()
            .SetFirst(1)
            .SetSecond("two")
            .SetThird(n => n * 1.5)
            .SetFourth((n, s) => s.Length > n)
            .Build();

        Assert.Equal(1, box.First);
        Assert.Equal("two", box.Second);
        Assert.Equal(1.5, box.Third);
        Assert.True(box.Fourth);
    }
}
