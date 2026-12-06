using Xunit;

namespace Steelax.TypeForge.Tests.General;

public class ContextBuilderTests
{
    [Fact]
    public void DoSomething_CanReadInstanceContext()
    {
        var builder = new ContextBuilder<string>("ctx");
        builder.DoSomething();
    }
}
