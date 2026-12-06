namespace Steelax.TypeForge.Tests.Types;

/// <summary>
///     A builder declared as a <c>ref struct</c>: the generator must emit the matching
///     <c>ref partial struct</c>.
/// </summary>
[TypeForgeBuilder]
public ref partial struct RefStructBuilder
{
    [ConstructFor]
    static int InternalBuild() => 42;
}
