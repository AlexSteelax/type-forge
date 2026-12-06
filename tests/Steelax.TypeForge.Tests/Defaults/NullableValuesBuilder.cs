namespace Steelax.TypeForge.Tests.Defaults;

/// <summary>
///     One explicit stage plus the terminal, with nullable parameters and <c>null</c> defaults: both
///     the value-type nullable (<c>int?</c>) and the reference nullable (<c>string?</c>) survive into
///     the generated stage and terminal methods, and <c>= null</c> is copied as the default. The
///     <c>Internal</c> service prefix is stripped from the public terminal name.
/// </summary>
[TypeForgeBuilder]
public partial struct NullableValuesBuilder
{
    [ConstructFor]
    [StepWith(0, "PickName")]
    static int InternalBuild(
        string? nickname = null,
        [StepFor(0)] string? breed = "Mixed",
        [StepFor(0)] int? temperament = null)
    {
        return HashCode.Combine(nickname ?? "Anonymous", breed ?? "Mixed", temperament ?? 0);
    }
}
