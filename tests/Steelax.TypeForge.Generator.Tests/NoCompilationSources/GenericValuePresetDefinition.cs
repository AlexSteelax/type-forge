using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    [TypeForgeBuilder]
    public readonly partial struct PropertyPresetBuilder<T>
    {
        private T SameAs => default!;

        [ConstructFor]
        private void InternalCall<T2>([Preset(nameof(SameAs))] T2 value)
        {
        }
    }

    [TypeForgeBuilder]
    public readonly partial struct FactoryPresetBuilder<T>
    {
        private T SameAs() => default!;

        [ConstructFor]
        private void InternalCall<T2>([Preset(nameof(SameAs))] T2 value)
        {
        }
    }

    [TypeForgeBuilder]
    public readonly partial struct StagePropertyPresetBuilder<T>
    {
        private T SameAs => default!;

        [ConstructFor]
        [StepWith(0, "SetValue")]
        static string InternalBuild<T2>([StepFor(0), Preset(nameof(SameAs))] T2 value)
        {
            return "";
        }
    }

    [TypeForgeBuilder]
    public readonly partial struct StageFactoryPresetBuilder<T>
    {
        private T SameAs() => default!;

        [ConstructFor]
        [StepWith(0, "SetValue")]
        static string InternalBuild<T2>([StepFor(0), Preset(nameof(SameAs))] T2 value)
        {
            return "";
        }
    }
}

