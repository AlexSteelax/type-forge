using Steelax.TypeForge;

namespace Steelax.TypeForge.Generator.Tests
{
    // Default values belong on the generated public stage/terminal methods, where callers may omit
    // the argument; the internal stage struct constructors are called by generated code with explicit
    // arguments, so copying the default there would be meaningless noise.
    [TypeForgeBuilder]
    public partial struct DefaultStageCtorBuilder
    {
        [ConstructFor]
        [StepWith(0, "PickName")]
        static int InternalBuild(
            string nickname = "Anonymous",
            [StepFor(0)] string breed = "Mixed",
            [StepFor(0)] int temperament = 5)
        {
            return HashCode.Combine(nickname, breed, temperament);
        }
    }
}
