using Xunit;

namespace Steelax.TypeForge.Tests.ReturnTypes;

public class EnumeratorBuilderTests
{
    [Fact]
    public void EnumeratorTerminal_IsDeferred()
    {
        using var enumerator = new EnumeratorBuilder().Build();
        var values = new List<int>();

        while (enumerator.MoveNext())
        {
            values.Add(enumerator.Current);
        }

        Assert.Equal(new[] { 1, 2, 3 }, values);
    }
}
