namespace Steelax.TypeForge.Tests.ReturnTypes;

/// <summary>
///     The <c>[ConstructFor]</c> method returns <c>void</c>: the generated terminal is void too,
///     simply forwarding the call. The <c>Internal</c> service prefix is stripped, so the public
///     terminal is <c>Build()</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct VoidBuilder
{
    [ConstructFor]
    static void InternalBuild()
    {
        // side effect only
    }
}
