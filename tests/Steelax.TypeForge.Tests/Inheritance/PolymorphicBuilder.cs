using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Inheritance;

/// <summary>
///     A pet is assembled from the same parts and finalized as one of several animals. Each path names
///     its own terminal method after itself and returns its own animal type: <c>AsCat</c> returns a
///     <c>Cat</c>, the inherited <c>AsDog(nickname, isTailDocked)</c> returns a <c>Dog</c> — only dogs
///     have their tails docked.
/// </summary>
[TypeForgeBuilder]
public partial struct PolymorphicBuilder
{
    enum StepNames
    {
        PickName,
        PickTemper
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    static Cat AsCat(
        string nickname,
        [StepFor(0)] string breed,
        [StepFor(1)] int temperament)
    {
        return new Cat(nickname, breed, temperament);
    }

    [ConstructFor(inherit = true)]
    static Dog AsDog(
        string nickname,
        string breed,
        int temperament,
        bool isTailDocked)
    {
        return new Dog(nickname, breed, temperament, isTailDocked);
    }
}
