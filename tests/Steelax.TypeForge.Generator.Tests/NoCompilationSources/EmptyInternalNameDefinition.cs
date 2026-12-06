using Steelax.TypeForge;

namespace Steelax.TypeForge.Generator.Tests
{
    // A [ConstructFor] method named exactly like the service "Internal" prefix would strip to an
    // empty public terminal name — TFG0011 reports it and no terminal is generated.
    [TypeForgeBuilder]
    public partial struct EmptyInternalNameBuilder
    {
        [ConstructFor]
        static int Internal() => 42;
    }
}
