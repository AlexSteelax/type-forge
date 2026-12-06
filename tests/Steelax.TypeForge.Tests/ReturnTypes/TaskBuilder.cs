namespace Steelax.TypeForge.Tests.ReturnTypes;

/// <summary>
///     The <c>[ConstructFor]</c> method returns <c>Task&lt;int&gt;</c> and is marked <c>async</c>: the
///     generated terminal simply forwards the returned task. The <c>Internal</c> service prefix is
///     stripped, so the public terminal is <c>Build()</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct TaskBuilder
{
    [ConstructFor]
    static async Task<int> InternalBuild()
    {
        await Task.Yield();
        return 42;
    }
}
