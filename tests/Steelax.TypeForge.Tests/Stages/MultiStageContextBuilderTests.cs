using Xunit;

namespace Steelax.TypeForge.Tests.Stages;

public class MultiStageContextBuilderTests
{
    [Fact]
    public void InstanceBuild_ContextThreadedThroughStages()
    {
        // The builder instance (with its context) is carried through StageArgs and Stage1Args,
        // so the terminal call on the last stage invokes _builder.Build(...).
        var result = new MultiStageContextBuilder<string>("ctx")
            .PickName("Siamese")
            .PickTemper(5)
            .Build("Murka");

        Assert.Equal("ctx|Murka:Siamese:5", result);
    }
}
