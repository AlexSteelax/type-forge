using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Inheritance;

/// <summary>
///     Several alternative terminal paths (plain <c>[ConstructFor]</c> methods without stage markup)
///     whose signatures are identical to the primary's — the only difference is the method name and
///     the animal type each terminal returns. The primary returns the <c>Animal</c> base; every
///     alternative path ends under its own name (<c>AsCat</c>, <c>AsDog</c>, <c>AsRat</c>,
///     <c>AsChicken</c>) with its own derived type.
/// </summary>
[TypeForgeBuilder]
public partial struct MultipleTerminalsBuilder
{
    enum StepNames
    {
        PickName
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    static Animal Build(string nickname, [StepFor(0)] string breed)
    {
        return new Cat(nickname, breed, 5);
    }

    [ConstructFor]
    static Cat AsCat(string nickname, string breed)
    {
        return new Cat(nickname, breed, 3);
    }

    [ConstructFor]
    static Dog AsDog(string nickname, string breed)
    {
        return new Dog(nickname, breed, 4, IsTailDocked: true);
    }

    [ConstructFor]
    static Rat AsRat(string nickname, string breed)
    {
        return new Rat(nickname, breed, 6);
    }

    [ConstructFor]
    static Chicken AsChicken(string nickname, string breed)
    {
        return new Chicken(nickname, breed, 2);
    }
}
