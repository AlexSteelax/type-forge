using Xunit;

namespace Steelax.TypeForge.Tests.ReturnTypes;

public class TaskBuilderTests
{
    [Fact]
    public async Task TaskTerminal_ForwardsTask()
    {
        Assert.Equal(42, await new TaskBuilder().Build());
    }
}
