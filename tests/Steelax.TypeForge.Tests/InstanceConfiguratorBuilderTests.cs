using Xunit;

namespace Steelax.TypeForge.Tests;

public class InstanceConfiguratorBuilderTests
{
    [Fact]
    public void ConfiguresExistingInstanceAndReturnsIt()
    {
        var entity = new ConfigurableEntity();

        var result = new InstanceConfiguratorBuilder<ConfigurableEntity>(entity)
            .Name("Worker")
            .Configure(10);

        Assert.Same(entity, result);
        Assert.Equal("Worker", result.Name);
        Assert.Equal(10, result.Priority);
    }
}
