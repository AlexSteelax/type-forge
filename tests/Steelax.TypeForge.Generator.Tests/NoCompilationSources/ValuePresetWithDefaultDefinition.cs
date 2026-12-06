using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // A [StepFor] parameter carrying both [Preset] and an explicit default value: the two are
    // competing ways to omit the argument, so TFG0008 (error) is reported.
    [TypeForgeBuilder]
    public partial struct ValuePresetWithDefaultBuilder
    {
        private const string DefaultBreed = "Mixed";

        [ConstructFor]
        [StepWith(0, "PickName")]
        static Context<string> Build(
            Context<string> left,
            [StepFor(0), Preset(nameof(DefaultBreed))] string breed = "Mixed")
        {
            return new Context<string>(true);
        }
    }
}
