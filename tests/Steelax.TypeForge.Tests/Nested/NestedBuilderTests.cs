using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests.Nested;

public class NestedBuilderTests
{
    [Fact]
    public void NestedGenericBuilder_EmitsUsableChain()
    {
        var spooler = new AsyncSpoolerHost.AsyncSpooler<int, string>();

        var result = spooler
            .PartitionBy(value => value.ToString())
            .Flush(new DummyFactory())
            .Build();

        Assert.Equal((0, null), result);
    }

    [Fact]
    public void NestedInGenericHost_EmitsUsableTerminal()
    {
        var value = new GenericHost<object>.SimpleBuilder().Build();

        Assert.Equal(42, value);
    }
}

public sealed class DummyFactory : IFactory<string>;
