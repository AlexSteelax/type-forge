using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // [StepWith(2, "Ghost")] references stage 2, but no parameter carries [StepFor(2)] and 2 is not the
    // terminal build order (1 is, the trailing "undefined" stage). The generator must emit TFG0001
    // (warning) and ignore the name, connecting stage 0 directly to the terminal stage.
    [TypeForgeBuilder]
    public partial struct GhostStepBuilder
    {
        [ConstructFor]
        [StepWith(0, "First")]
        [StepWith(2, "Ghost")]
        static Context<(TValue, TKey)> Build<TValue, TKey>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Context<(TValue, TKey)>(true);
        }
    }
}
