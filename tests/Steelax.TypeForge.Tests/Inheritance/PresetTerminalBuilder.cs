using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Inheritance;

/// <summary>
///     Several <c>[ConstructFor(inherit = true)]</c> paths, each introducing its own terminal generic
///     (<c>[Preset(typeof(...))]</c>) and a matching terminal argument of that generic type. The
///     generics differ by name (<c>TCat</c>, <c>TDog</c>, <c>TRat</c>, <c>TChicken</c>) but all close to
///     the same preset type, so every path yields a terminal with both a free-generic flavour and a
///     preset-applied flavour.
/// </summary>
[TypeForgeBuilder]
public partial struct PresetTerminalBuilder
{
    enum StepNames
    {
        Warm
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.Warm))]
    static Context<TKey> Build<TKey>([StepFor(0)] IFactory<TKey> keyFactory)
    {
        return new Context<TKey>(true);
    }

    [ConstructFor(inherit = true)]
    static Context<(TKey, TCat)> AsCat<TKey, [Preset(typeof(RestrictedStruct<>))] TCat>(
        IFactory<TKey> keyFactory,
        IFactory<TKey, TCat> catFactory)
        where TCat : struct, IRestrictedStruct<TKey>
    {
        return new Context<(TKey, TCat)>(true);
    }

    [ConstructFor(inherit = true)]
    static Context<(TKey, TDog)> AsDog<TKey, [Preset(typeof(RestrictedStruct<>))] TDog>(
        IFactory<TKey> keyFactory,
        IFactory<TKey, TDog> dogFactory)
        where TDog : struct, IRestrictedStruct<TKey>
    {
        return new Context<(TKey, TDog)>(true);
    }

    [ConstructFor(inherit = true)]
    static Context<(TKey, TRat)> AsRat<TKey, [Preset(typeof(RestrictedStruct<>))] TRat>(
        IFactory<TKey> keyFactory,
        IFactory<TKey, TRat> ratFactory)
        where TRat : struct, IRestrictedStruct<TKey>
    {
        return new Context<(TKey, TRat)>(true);
    }

    [ConstructFor(inherit = true)]
    static Context<(TKey, TChicken)> AsChicken<TKey, [Preset(typeof(RestrictedStruct<>))] TChicken>(
        IFactory<TKey> keyFactory,
        IFactory<TKey, TChicken> chickenFactory)
        where TChicken : struct, IRestrictedStruct<TKey>
    {
        return new Context<(TKey, TChicken)>(true);
    }
}
