using Steelax.TypeForge;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     Nullable parameters and <c>null</c> defaults on the <c>[ConstructFor]</c> method: both the
///     value-type nullable (<c>int?</c>) and the reference nullable (<c>string?</c>) survive into the
///     generated stage methods, and <c>= null</c> is copied as the default.
/// </summary>
[TypeForgeBuilder]
public partial struct NullableValuesBuilder
{
    enum StepNames
    {
        PickName,
        PickTemper
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    static Pet Build(
        string? nickname = null,
        [StepFor(0)] string? breed = "Mixed",
        [StepFor(1)] int? temperament = null)
    {
        return new Pet(nickname ?? "Anonymous", breed ?? "Mixed", temperament ?? 0, IsTailDocked: false);
    }
}
