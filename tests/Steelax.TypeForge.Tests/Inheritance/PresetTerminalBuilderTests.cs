using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests.Inheritance;

public class PresetTerminalBuilderTests
{
    private sealed class KeyFactory : IFactory<int>;

    private readonly record struct ExplicitCat : IRestrictedStruct<int>;
    private readonly record struct ExplicitDog : IRestrictedStruct<int>;
    private readonly record struct ExplicitRat : IRestrictedStruct<int>;
    private readonly record struct ExplicitChicken : IRestrictedStruct<int>;

    private sealed class CatFactory : IFactory<int, RestrictedStruct<int>>;
    private sealed class CatFactoryExplicit : IFactory<int, ExplicitCat>;
    private sealed class DogFactory : IFactory<int, RestrictedStruct<int>>;
    private sealed class DogFactoryExplicit : IFactory<int, ExplicitDog>;
    private sealed class RatFactory : IFactory<int, RestrictedStruct<int>>;
    private sealed class RatFactoryExplicit : IFactory<int, ExplicitRat>;
    private sealed class ChickenFactory : IFactory<int, RestrictedStruct<int>>;
    private sealed class ChickenFactoryExplicit : IFactory<int, ExplicitChicken>;

    [Fact]
    public void PrimaryTerminal_Build()
    {
        var result = new PresetTerminalBuilder()
            .Warm<int>(new KeyFactory())
            .Build();

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void AsCat_PresetFlavour()
    {
        var result = new PresetTerminalBuilder()
            .Warm<int>(new KeyFactory())
            .AsCat(new CatFactory());

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void AsCat_FreeFlavour()
    {
        var result = new PresetTerminalBuilder()
            .Warm<int>(new KeyFactory())
            .AsCat<ExplicitCat>(new CatFactoryExplicit());

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void AsDog_PresetFlavour()
    {
        var result = new PresetTerminalBuilder()
            .Warm<int>(new KeyFactory())
            .AsDog(new DogFactory());

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void AsDog_FreeFlavour()
    {
        var result = new PresetTerminalBuilder()
            .Warm<int>(new KeyFactory())
            .AsDog<ExplicitDog>(new DogFactoryExplicit());

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void AsRat_PresetFlavour()
    {
        var result = new PresetTerminalBuilder()
            .Warm<int>(new KeyFactory())
            .AsRat(new RatFactory());

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void AsRat_FreeFlavour()
    {
        var result = new PresetTerminalBuilder()
            .Warm<int>(new KeyFactory())
            .AsRat<ExplicitRat>(new RatFactoryExplicit());

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void AsChicken_PresetFlavour()
    {
        var result = new PresetTerminalBuilder()
            .Warm<int>(new KeyFactory())
            .AsChicken(new ChickenFactory());

        Assert.True((bool)result.Created);
    }

    [Fact]
    public void AsChicken_FreeFlavour()
    {
        var result = new PresetTerminalBuilder()
            .Warm<int>(new KeyFactory())
            .AsChicken<ExplicitChicken>(new ChickenFactoryExplicit());

        Assert.True((bool)result.Created);
    }
}
