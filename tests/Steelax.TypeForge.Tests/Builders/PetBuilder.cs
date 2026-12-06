using Steelax.TypeForge;

namespace Steelax.TypeForge.Tests;

public sealed record Pet(string Nickname, string Breed, int Temperament, bool IsTailDocked);

/// <summary>
///     A pet is assembled from the same parts and finalized either as a cat or as a dog. Each path
///     names its own terminal method after itself: <c>AsCat(nickname)</c> (no docked tail) and
///     <c>AsDog(nickname, isTailDocked)</c> — only dogs have their tails docked.
/// </summary>
[TypeForgeBuilder]
public partial struct PetBuilder
{
    enum StepNames
    {
        PickName,
        PickTemper
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    static Pet AsCat(
        string nickname,
        [StepFor(0)] string breed,
        [StepFor(1)] int temperament)
    {
        return new Pet(nickname, breed, temperament, IsTailDocked: false);
    }

    [ConstructFor(inherit = true)]
    static Pet AsDog(
        string nickname,
        string breed,
        int temperament,
        bool isTailDocked)
    {
        return new Pet(nickname, breed, temperament, isTailDocked);
    }
}
