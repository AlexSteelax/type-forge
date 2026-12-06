namespace Steelax.TypeForge.Tests.Pattern;

public sealed record User(string Email, int Age);

/// <summary>
///     All business validation happens in the terminal <c>Build</c> method — the single atomic
///     decision point where every argument of every step is already on hand.
/// </summary>
[TypeForgeBuilder]
public partial struct ValidationBuilder
{
    [ConstructFor]
    [StepWith(0, "Email")]
    [StepWith(1, "Age")]
    static User Build(
        [StepFor(0)] string email,
        [StepFor(1)] int age)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentOutOfRangeException.ThrowIfNegative(age);
        return new User(email, age);
    }
}
