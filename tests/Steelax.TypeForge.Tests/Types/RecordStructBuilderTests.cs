using Xunit;

namespace Steelax.TypeForge.Tests.Types;

public class RecordStructBuilderTests
{
    [Fact]
    public void RecordStructBuilder_GeneratesPartialRecordStruct()
    {
        Assert.Equal(42, new RecordStructBuilder().Build());
    }
}
