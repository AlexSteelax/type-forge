using Steelax.TypeForge;

namespace Steelax.TypeForge.Generator.Tests
{
    public sealed record CollisionBox<T>(T Value);

    // A generic preset while its stage also declares arguments is a collision: with arguments present
    // the preset belongs on the argument, not on the generic. The generator must emit TFG0014 (error).
    [TypeForgeBuilder]
    public partial struct PresetCollisionBuilder
    {
        private static readonly CollisionBox<string> DefaultBox = new("x");

        [ConstructFor]
        [StepWith(0, "SetBox")]
        static string Build<[StepFor(0), Preset(typeof(string))] T>(
            [StepFor(0), Preset(nameof(DefaultBox))] CollisionBox<T> box)
        {
            return box.Value;
        }
    }
}
