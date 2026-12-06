namespace Steelax.TypeForge.Tests.ReturnTypes;

/// <summary>
///     The <c>[ConstructFor]</c> method is an iterator returning <c>IEnumerable&lt;int&gt;</c> via
///     <c>yield</c>: the generated terminal simply forwards the deferred sequence. The
///     <c>Internal</c> service prefix is stripped, so the public terminal is <c>Build()</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct EnumerableBuilder
{
    [ConstructFor]
    static IEnumerable<int> InternalBuild()
    {
        yield return 1;
        yield return 2;
        yield return 3;
    }
}
