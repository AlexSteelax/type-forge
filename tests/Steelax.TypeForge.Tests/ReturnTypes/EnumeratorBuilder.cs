namespace Steelax.TypeForge.Tests.ReturnTypes;

/// <summary>
///     The <c>[ConstructFor]</c> method is an iterator returning <c>IEnumerator&lt;int&gt;</c> via
///     <c>yield</c>: the generated terminal simply forwards the deferred enumerator. The
///     <c>Internal</c> service prefix is stripped, so the public terminal is <c>Build()</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct EnumeratorBuilder
{
    [ConstructFor]
    static IEnumerator<int> InternalBuild()
    {
        yield return 1;
        yield return 2;
        yield return 3;
    }
}
