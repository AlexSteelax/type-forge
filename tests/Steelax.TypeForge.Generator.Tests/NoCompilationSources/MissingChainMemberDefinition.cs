using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // An inheritor must declare every chain member of the primary by name. The primary chain carries
    // the stage field 'keySelector' and the stage generics 'TValue'/'TKey' — 'keySelector' and
    // 'TValue' are both missing from the inheritor. The generator must emit TFG0005 (error) for each.
    [TypeForgeBuilder]
    public partial struct MissingChainMemberBuilder
    {
        [ConstructFor]
        [StepWith(0, "PartitionBy")]
    
        static Context<(TValue, TKey)> Build<TValue, TKey>(
            Context<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Context<(TValue, TKey)>(true);
        }

        [ConstructFor(inherit = true)]
        static Context<(TKey, TWarm)> Build<TKey, TWarm>(
            Context<TKey> left,
            CustomOptions options,
            IFactory<TKey, TKey, TWarm> warmFactory)
        {
            return new Context<(TKey, TWarm)>(true);
        }
    }
}
