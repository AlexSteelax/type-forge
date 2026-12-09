using Steelax.TypeForge;

namespace Steelax.TypeForge.Generator.Tests
{
    public sealed record StepForBox<T>(T Value);

    // A generic that is already introduced by mention in a stage argument does not need its own
    // [StepFor] tag — marking it as well is a collision. The generator must emit TFG0015 (error).
    [TypeForgeBuilder]
    public partial struct StepForCollisionBuilder
    {
        [ConstructFor]
        [StepWith(0, "SetBox")]
        static string Build<[StepFor(0)] T>([StepFor(0)] StepForBox<T> box)
        {
            return box.Value.ToString() ?? "";
        }
    }
}
