using Xunit;

namespace Steelax.TypeForge.Tests.Stages;

public class GenericSingleStepBuilderTests
{
    [Fact]
    public void SingleStepGeneric_InternalPrefix_GeneratesPublicBuild()
    {
        Assert.Equal(42, new GenericSingleStepBuilder().Build(42));
    }
}
