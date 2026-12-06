using System.Numerics;

namespace Steelax.TypeForge.Tests.Pattern;

/// <summary>
///     Type-level currying: four steps, each carrying a function that introduces its own generic
///     (<c>T1</c> → <c>T2</c> → <c>T3</c> → <c>T4</c>), and a terminal that takes a function
///     accepting all four accumulated generics — the generic environment is threaded through every
///     stage.
/// </summary>
[TypeForgeBuilder]
public partial struct CurryingBuilder
{
    enum StepNames
    {
        Func1,
        Func2,
        Func3,
        Func4
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.Func1))]
    [StepWith(1, nameof(StepNames.Func2))]
    [StepWith(2, nameof(StepNames.Func3))]
    [StepWith(3, nameof(StepNames.Func4))]
    static TResult Apply<T1, T2, T3, T4, TResult>(
        [StepFor(0)] Func<T1> map1,
        [StepFor(1)] Func<T1, T2> map2,
        [StepFor(2)] Func<T2, T3> map3,
        [StepFor(3)] Func<T3, T4> map4,
        Func<T1, T2, T3, T4, TResult> combine)
        where T1: INumber<T1>
        where T2: INumber<T2>
        where T3: INumber<T3>
        where T4: INumber<T4>
        where TResult : INumber<TResult>
    {
        var v1 = map1.Invoke();
        var v2 = map2.Invoke(v1);
        var v3 = map3.Invoke(v2);
        var v4 = map4.Invoke(v3);
        return combine.Invoke(v1, v2, v3, v4);
    }
}
