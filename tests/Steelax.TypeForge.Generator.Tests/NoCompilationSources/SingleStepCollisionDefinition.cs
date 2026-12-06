using Steelax.TypeForge;

namespace Steelax.TypeForge.Generator.Tests
{
    // A single-step [ConstructFor] method (no [StepFor] markup) must carry the "Internal" service
    // prefix: the generated public terminal is emitted directly on the struct under the stripped
    // name, so a same-named public method would collide with the user's private one. Without the
    // prefix no public terminal is generated — TFG0010 reports it.
    [TypeForgeBuilder]
    public partial struct SingleStepCollisionBuilder
    {
        [ConstructFor]
        static int Build() => 42;
    }
}
