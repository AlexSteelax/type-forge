using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // When the primary seals the terminal with [SealWith], an inheritor may not use [DoneWith] —
    // the generator must emit TFG0004 (error).
    [TypeForgeBuilder]
    public partial struct InvalidHigherTerminalNameBuilder
    {
        [ConstructFor]
        [SealWith("AsDog")]
        static Fuse<(TKey, TValue)> Build<TKey, TValue>(
            Fuse<TValue> left,
            [StepFor(0)] MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Fuse<(TKey, TValue)>(true);
        }

        [ConstructFor(inherit = true)]
        [DoneWith("AsCat")]
        static Fuse<(TKey, TValue, TWarm)> Build<TKey, TValue, TWarm>(
            Fuse<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey, TValue, TWarm> warmFactory)
        {
            return new Fuse<(TKey, TValue, TWarm)>(true);
        }
    }
}
