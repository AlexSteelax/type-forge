namespace Steelax.TypeForge.Tests.General;

/// <summary>
///     The <c>[ConstructFor]</c> method is marked <c>[Obsolete]</c>: the generated terminal forwards the
///     call, so the obsolete-member warning (CS0618) is suppressed in the generated code via pragma.
///     The <c>Internal</c> service prefix is stripped, so the public terminal is <c>Build()</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct ObsoleteBuilder
{
    [ConstructFor]
    [Obsolete("use the generated chain instead")]
    static void InternalBuild()
    {
    }
}
