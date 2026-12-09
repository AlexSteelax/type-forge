using Xunit;

namespace Steelax.TypeForge.Tests.Stages;

public class ParamsArrayBuilderTests
{
    [Fact]
    public void TrailingArray_IsEmittedAsParams()
    {
        // The generated entry takes `params string[] tags`, so the call is variadic.
        var result = new ParamsArrayBuilder()
            .SetTags("a", "b", "c")
            .Build("tags");

        Assert.Equal("tags:a,b,c", result);
    }

    [Fact]
    public void TrailingArray_StillAcceptsExplicitArray()
    {
        var result = new ParamsArrayBuilder()
            .SetTags(["x"])
            .Build("one");

        Assert.Equal("one:x", result);
    }
}
