using Steelax.TypeForge.Tests.Common;
using Xunit;

namespace Steelax.TypeForge.Tests;

public class AnimalPresetBuilderTests
{
    private readonly record struct ExplicitCat : IRestrictedStruct<int>;
    private readonly record struct ExplicitDog : IRestrictedStruct<int>;
    private readonly record struct ExplicitRat : IRestrictedStruct<int>;

    private sealed class CatFactory : IFactory<int, int, RestrictedStruct<int>>;
    private sealed class CatFactoryExplicit : IFactory<int, int, ExplicitCat>;
    private sealed class DogFactory : IFactory<int, int, RestrictedStruct<int>>;
    private sealed class DogFactoryExplicit : IFactory<int, int, ExplicitDog>;
    private sealed class RatFactory : IFactory<int, int, RestrictedStruct<int>>;
    private sealed class RatFactoryExplicit : IFactory<int, int, ExplicitRat>;

    [Fact]
    public void AsCat_PresetFlavour()
    {
        var result = new AnimalPresetBuilder()
            .PartitionBy<int, int>(static s => s)
            .AsCat(new Fuse<int>(false), new CustomOptions(), new CatFactory());

        Assert.True(result.Created);
    }

    [Fact]
    public void AsCat_FreeFlavour()
    {
        var result = new AnimalPresetBuilder()
            .PartitionBy<int, int>(static s => s)
            .AsCat<ExplicitCat>(new Fuse<int>(false), new CustomOptions(), new CatFactoryExplicit());

        Assert.True(result.Created);
    }

    [Fact]
    public void AsDog_PresetFlavour()
    {
        var result = new AnimalPresetBuilder()
            .PartitionBy<int, int>(static s => s)
            .AsDog(new Fuse<int>(false), new CustomOptions(), new DogFactory());

        Assert.True(result.Created);
    }

    [Fact]
    public void AsDog_FreeFlavour()
    {
        var result = new AnimalPresetBuilder()
            .PartitionBy<int, int>(static s => s)
            .AsDog<ExplicitDog>(new Fuse<int>(false), new CustomOptions(), new DogFactoryExplicit());

        Assert.True(result.Created);
    }

    [Fact]
    public void AsRat_PresetFlavour()
    {
        var result = new AnimalPresetBuilder()
            .PartitionBy<int, int>(static s => s)
            .AsRat(new Fuse<int>(false), new CustomOptions(), new RatFactory());

        Assert.True(result.Created);
    }

    [Fact]
    public void AsRat_FreeFlavour()
    {
        var result = new AnimalPresetBuilder()
            .PartitionBy<int, int>(static s => s)
            .AsRat<ExplicitRat>(new Fuse<int>(false), new CustomOptions(), new RatFactoryExplicit());

        Assert.True(result.Created);
    }
}
