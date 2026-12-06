using Steelax.TypeForge;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     The <c>[ConstructFor]</c> method is marked <c>[Obsolete]</c>: the generated terminal forwards the
///     call, so the obsolete-member warning (CS0618) is suppressed in the generated code via pragma.
/// </summary>
[TypeForgeBuilder]
public partial struct ObsoleteBuilder
{
    [ConstructFor]
    [StepWith(0, "PickName")]
    [Obsolete("use the generated chain instead")]
    static Pet Build(string nickname, [StepFor(0)] string breed)
    {
        return new Pet(nickname, breed, 5, IsTailDocked: false);
    }
}
