using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Defaults;

/// <summary>
///     An enum default on a <c>[StepFor]</c> parameter. The enum lives in a different namespace than
///     the builder, so the generated code must qualify it with <c>global::</c> — a verbatim copy of the
///     user's <c>Flavor.Vanilla</c> would not compile inside the generated file.
/// </summary>
[TypeForgeBuilder]
public partial struct EnumDefaultBuilder
{
    [ConstructFor]
    [StepWith(0, "PickFlavor")]
    static string InternalBuild(
        string nickname = "Anonymous",
        [StepFor(0)] Flavor flavor = Flavor.Vanilla)
    {
        return $"{nickname}:{flavor}";
    }
}
