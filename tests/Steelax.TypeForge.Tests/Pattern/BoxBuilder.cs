namespace Steelax.TypeForge.Tests.Pattern;

public sealed record Box<T1, T2, T3, T4>(T1 First, T2 Second, T3 Third, T4 Fourth);

/// <summary>
///     The most common shape: each step accumulates one value of a distinct primitive type and
///     introduces its own generic (<c>T1</c> → <c>T2</c> → <c>T3</c> → <c>T4</c>), and the terminal
///     materializes a class carrying all four generics.
/// </summary>
[TypeForgeBuilder]
public partial struct BoxBuilder
{
    enum StepNames
    {
        SetFirst,
        SetSecond,
        SetThird,
        SetFourth
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.SetFirst))]
    [StepWith(1, nameof(StepNames.SetSecond))]
    [StepWith(2, nameof(StepNames.SetThird))]
    [StepWith(3, nameof(StepNames.SetFourth))]
    static Box<T1, T2, T3, T4> Build<T1, T2, T3, T4>(
        [StepFor(0)] T1 first,
        [StepFor(1)] T2 second,
        [StepFor(2)] Func<T1, T3> third,
        [StepFor(3)] Func<T1, T2, T4> fourth)
    {
        return new Box<T1, T2, T3, T4>(first, second, third(first), fourth(first, second));
    }
}
