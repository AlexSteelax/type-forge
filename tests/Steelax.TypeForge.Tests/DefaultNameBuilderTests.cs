using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class DefaultNameBuilderTests
{
    [Fact]
    public void SingleStageChain_DefaultsToParameters()
    {
        // No [StepWith] names, no [StepFor] orders: everything lands in the default StageArgs stage,
        // whose method name is derived from the parameter names (LeftOptionsKeySelector).
        var result = new DefaultNameBuilder()
            .LeftOptionsKeySelector(new Fuse<int>(false), new CustomOptions(), static s => s);

        Assert.True(result.Created);
    }
}