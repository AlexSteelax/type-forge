using Steelax.TypeForge;

namespace Steelax.TypeForge.Generator.Tests
{
    // A factory builder ([TypeForgeBuilder(IsFactory = true)]) must have only static [ConstructFor]
    // methods: the chain carries no builder instance, so an instance method would need the `_builder`
    // field that is not emitted. The generator must emit TFG0013 (error).
    [TypeForgeBuilder(IsFactory = true)]
    public partial struct FactoryInstanceBuilder
    {
        [ConstructFor]
        [StepWith(0, "SetName")]
        string Build([StepFor(0)] string name)
        {
            return name;
        }
    }
}
