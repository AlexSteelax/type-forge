namespace Steelax.TypeForge.Tests.ReturnTypes;

/// <summary>
///     The <c>[ConstructFor]</c> method returns a named tuple <c>(int X, int Y)</c>: the generated
///     terminal should preserve the element names so callers can use <c>.X</c>/<c>.Y</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct NamedTupleBuilder
{
    [ConstructFor]
    static (int X, int Y) InternalBuild() => (1, 2);
}
