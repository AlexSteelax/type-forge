namespace Steelax.TypeForge.Tests.ReturnTypes;

/// <summary>
///     The <c>[ConstructFor]</c> method returns an unnamed tuple <c>(int, int)</c>: the generated
///     terminal forwards it as-is.
/// </summary>
[TypeForgeBuilder]
public partial struct TupleBuilder
{
    [ConstructFor]
    static (int, int) InternalBuild() => (1, 2);
}
