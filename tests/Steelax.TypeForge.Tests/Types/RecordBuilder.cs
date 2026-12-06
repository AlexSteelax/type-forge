namespace Steelax.TypeForge.Tests.Types;

/// <summary>
///     A builder declared as a <c>record</c>: the generator must emit the matching <c>partial record</c>.
/// </summary>
[TypeForgeBuilder]
public partial record RecordBuilder
{
    [ConstructFor]
    static int InternalBuild() => 42;
}
