using Xunit;

namespace Steelax.TypeForge.Tests.General;

public class ObsoleteBuilderTests
{
    [Fact]
    public void ObsoleteConstructFor_IsSuppressedInGeneratedCode()
    {
        new ObsoleteBuilder().Build();
    }
}
