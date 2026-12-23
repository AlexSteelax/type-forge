using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // [Preset(nameof(T))] closes a chain generic to the builder's own type parameter T: both the
    // single-step terminal and the stepfor transition must expose a free-generic flavour and a preset
    // flavour in which the generic is substituted with the builder's T (in scope in generated code).
    [TypeForgeBuilder]
    public readonly partial struct BuilderTerminalPresetBuilder<T>
    {
        [ConstructFor]
        private void InternalCall<[Preset(nameof(T))] T2>()
        {
        }
    }

    [TypeForgeBuilder]
    public partial struct BuilderStepForPresetBuilder<T>
    {
        [ConstructFor]
        [StepWith(0, "SetValue")]
        static string InternalBuild<[StepFor(0), Preset(nameof(T))] TValue>(
            [StepFor(0)] string key)
        {
            return key + typeof(TValue).Name;
        }
    }
}
