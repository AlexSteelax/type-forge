using Steelax.TypeForge;

namespace Steelax.TypeForge.Tests;

public sealed record Pet(string Nickname, string Breed, int Temperament, bool IsTailDocked);

/// <summary>
///     A pet is assembled from the same parts and finalized either as a cat or as a dog. The chain is
///     sealed, so the polymorphic terminals <c>AsCat()</c> / <c>AsDog()</c> are strictly empty; the dog
///     path supplies its own argument (a docked tail) on the shared trailing "undefined" stage — only
///     dogs have their tails docked.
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
    [SealWith("AsCat")]
    [DoneWith("GiveTail")]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    static Pet Build(
        string nickname,
        [StepFor(0)] string breed,
        [StepFor(1)] int temperament)
    {
        return new Pet(nickname, breed, temperament, IsTailDocked: false);
    }

    [ConstructFor(inherit = true)]
    [SealWith("AsDog")]
    static Pet Build(
        string nickname,
        string breed,
        int temperament,
        bool isTailDocked)
    {
        return new Pet(nickname, breed, temperament, isTailDocked);
    }
}
