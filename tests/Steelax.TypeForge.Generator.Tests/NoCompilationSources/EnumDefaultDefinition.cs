using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Defaults;

namespace Steelax.TypeForge.Generator.Tests
{
    // Default values of custom types (enum member, default(SomeStruct)) are referenced by simple name
    // in the user's file, where a using directive resolves them. The generated file carries no usings
    // and sits in the parent namespace, so the generator must re-emit these defaults fully-qualified
    // (global::...Flavor.Vanilla, default(global::...Size)) or the generated code would not compile.
    [TypeForgeBuilder]
    public partial struct EnumDefaultBuilder
    {
        [ConstructFor]
        [StepWith(0, "PickFlavor")]
        static string InternalBuild(
            string nickname = "Anonymous",
            [StepFor(0)] Flavor flavor = Flavor.Vanilla,
            [StepFor(0)] Size size = default(Size))
        {
            return nickname + flavor + size;
        }
    }
}

namespace Steelax.TypeForge.Generator.Tests.Defaults
{
    public enum Flavor { Vanilla, Chocolate, Strawberry }

    public readonly record struct Size(int Width, int Height);
}
