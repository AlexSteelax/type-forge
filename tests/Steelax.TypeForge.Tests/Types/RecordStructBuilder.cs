namespace Steelax.TypeForge.Tests.Types;

/// <summary>
///     A builder declared as a <c>record struct</c>: the generator must emit the matching
///     <c>partial record struct</c>.
/// </summary>
[TypeForgeBuilder]
public partial record struct RecordStructBuilder
{
    [ConstructFor]
    static int InternalBuild() => 42;
}
