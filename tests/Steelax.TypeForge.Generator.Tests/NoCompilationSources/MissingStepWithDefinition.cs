using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // A [StepFor] stage without a matching [StepWith] name: transition method names are never
    // derived from argument or generic names, so TFG0012 (error) is reported.
    [TypeForgeBuilder]
    public partial struct MissingStepWithBuilder
    {
        [ConstructFor]
        static Context<(TKey, TValue)> Build<TKey, TValue>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector)
        {
            return new Context<(TKey, TValue)>(true);
        }
    }
}
