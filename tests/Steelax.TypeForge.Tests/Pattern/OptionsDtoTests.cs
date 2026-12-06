using Xunit;

namespace Steelax.TypeForge.Tests.Pattern;

public class OptionsDtoTests
{
    [Fact]
    public void Configure_FillsDtoThroughTheChain()
    {
        var dto = new OptionsDto();
        dto.SetName("Worker").SetPriority(3).Configure();

        Assert.Equal("Worker", dto.Name);
        Assert.Equal(3, dto.Priority);
    }
}
