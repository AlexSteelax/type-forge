namespace Steelax.TypeForge.Tests.Types;

/// <summary>
///     A builder declared as a class: the generator must emit the matching <c>partial class</c>. The
///     <c>Internal</c> service prefix is stripped from the generated public terminal (<c>Build()</c>).
/// </summary>
[TypeForgeBuilder]
public partial class ClassBuilder
{
    [ConstructFor]
    static int InternalBuild() => 42;
}
