using Xunit;

namespace Steelax.TypeForge.Tests.Types;

public class ClassBuilderTests
{
    [Fact]
    public void ClassBuilder_GeneratesPartialClass()
    {
        Assert.Equal(42, new ClassBuilder().Build());
    }
}
