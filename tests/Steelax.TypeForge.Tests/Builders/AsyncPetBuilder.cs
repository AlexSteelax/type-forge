using Steelax.TypeForge;
using System.Threading.Tasks;

namespace Steelax.TypeForge.Tests;

/// <summary>
///     The <c>[ConstructFor]</c> methods return <c>Task&lt;Pet&gt;</c> and are marked <c>async</c>: the
///     generated terminal methods simply forward the returned task, so no generator change is needed.
/// </summary>
[TypeForgeBuilder]
public partial struct AsyncPetBuilder
{
    enum StepNames
    {
        PickName,
        PickTemper
    }

    [ConstructFor]
    [StepWith(0, nameof(StepNames.PickName))]
    [StepWith(1, nameof(StepNames.PickTemper))]
    static async Task<Pet> AsCat(
        string nickname,
        [StepFor(0)] string breed,
        [StepFor(1)] int temperament)
    {
        await Task.Yield();
        return new Pet(nickname, breed, temperament, IsTailDocked: false);
    }

    [ConstructFor(inherit = true)]
    static async Task<Pet> AsDog(
        string nickname,
        string breed,
        int temperament,
        bool isTailDocked)
    {
        await Task.Yield();
        return new Pet(nickname, breed, temperament, isTailDocked);
    }
}
