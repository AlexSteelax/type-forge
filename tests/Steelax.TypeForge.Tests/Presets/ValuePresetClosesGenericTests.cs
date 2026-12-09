using Xunit;

namespace Steelax.TypeForge.Tests.Presets;

public class ValuePresetClosesGenericTests
{
    [Fact]
    public void PresetFlavour_ClosesGenericFromMemberType()
    {
        // The zero-argument preset flavour substitutes DefaultBox (Box<string>), which closes T to
        // string without any [Preset] on the generic itself.
        var result = ValuePresetClosesGenericBuilder.SetBox().Build("preset");

        Assert.Equal("preset:x", result);
    }

    [Fact]
    public void FreeFlavour_InfersGenericFromArgument()
    {
        var result = ValuePresetClosesGenericBuilder.SetBox(new Box<int>(7)).Build("free");

        Assert.Equal("free:7", result);
    }
}
