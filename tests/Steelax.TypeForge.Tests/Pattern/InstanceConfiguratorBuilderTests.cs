using Xunit;

namespace Steelax.TypeForge.Tests.Pattern;

public class InstanceConfiguratorBuilderTests
{
    [Fact]
    public void ConfiguresExistingInstanceAndReturnsIt()
    {
        var entity = new ConfigurableEntity();

        var result = new InstanceConfiguratorBuilder<ConfigurableEntity>(entity)
            .Name("Worker")
            .Priority(10)
            .Configure();

        Assert.Same(entity, result);
        Assert.Equal((string?)"Worker", (string?)result.Name);
        Assert.Equal(10, result.Priority);
    }
}
