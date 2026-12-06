using Xunit;

namespace Steelax.TypeForge.Tests.Types;

public class RecordBuilderTests
{
    [Fact]
    public void RecordBuilder_GeneratesPartialRecord()
    {
        Assert.Equal(42, new RecordBuilder().Build());
    }
}
