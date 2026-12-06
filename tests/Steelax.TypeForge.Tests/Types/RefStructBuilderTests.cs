using Xunit;

namespace Steelax.TypeForge.Tests.Types;

public class RefStructBuilderTests
{
    [Fact]
    public void RefStructBuilder_GeneratesPartialRefStruct()
    {
        Assert.Equal(42, new RefStructBuilder().Build());
    }
}
