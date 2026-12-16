using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    // No [StepWith]/[StepFor] markup on any method: every [ConstructFor] method is its own standalone
    // single-step terminal emitted directly on the struct (each keeps its own signature and name, so
    // the 'Internal' service prefix is required to name the generated public terminals).
    [TypeForgeBuilder]
    public partial struct StandaloneTerminalsBuilder
    {
        [ConstructFor]
        static Context<(TValue, TKey)> InternalBuild<TValue, TKey>(
            Context<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options)
        {
            return new Context<(TValue, TKey)>(true);
        }

        [ConstructFor]
        static Context<(TValue, TKey, TWarm)> InternalBuildWarm<TValue, TKey, TWarm>(
            Context<TValue> left,
            MapSelector<TValue, TKey> keySelector,
            CustomOptions options,
            IFactory<TKey, TValue, TWarm> warmFactory)
        {
            return new Context<(TValue, TKey, TWarm)>(true);
        }
    }
}
