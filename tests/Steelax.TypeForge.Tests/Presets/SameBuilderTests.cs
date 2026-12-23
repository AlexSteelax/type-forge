using Xunit;

namespace Steelax.TypeForge.Tests.Presets;

public class SameBuilderTests
{
    [Fact]
    public void TerminalPreset_PinsGenericToBuilderType()
    {
        new SameBuilder<string>().Call();          // T2 := T = string
        new SameBuilder<string>().Call<object>();  // free, T2 := object
    }

    [Fact]
    public void StepForPreset_PinsGenericToBuilderType()
    {
        Assert.Equal("k:String", new SameBuilderStepFor<string>().SetValue("k").Build());
        Assert.Equal("k:Int32", new SameBuilderStepFor<string>().SetValue<int>("k").Build());
    }
}
