namespace Steelax.TypeForge.Tests.General;

/// <summary>
///     A generic single-step builder with no <c>[StepFor]</c> markup: the whole chain is a single
///     terminal build stage emitted directly on the struct. The <c>Internal</c> service prefix is
///     stripped, so the public terminal is <c>Build&lt;TValue, TKey&gt;</c> with the generics, tuple
///     return type and parameters carried forward.
/// </summary>
[TypeForgeBuilder]
public readonly partial struct ContextBuilder<T>(T context) where T: class
{
    [ConstructFor]
    void InternalDoSomething()
    {
        _ = context;
    }
}
