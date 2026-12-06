using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // A [Preset] whose member target does not exist on the builder: the name resolves neither to a
    // field nor to a parameterless method, so TFG0007 (error) is reported. The same applies to a
    // string target on a generic parameter whose factory method is missing.
    [TypeForgeBuilder]
    public partial struct MissingPresetTargetBuilder
    {
        [ConstructFor]
        [StepWith(0, "PickName")]
        static Context<string> Build(
            Context<string> left,
            [StepFor(0), Preset(nameof(NoSuchMember))] string breed)
        {
            return new Context<string>(true);
        }
    }
}
