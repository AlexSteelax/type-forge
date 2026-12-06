namespace Steelax.TypeForge.Tests.Stages;

/// <summary>
///     A generic single-step builder with no <c>[StepFor]</c> markup: the whole chain is a single
///     terminal build stage emitted directly on the struct. The <c>Internal</c> service prefix is
///     stripped, so the public terminal is <c>Build&lt;T&gt;</c>.
/// </summary>
[TypeForgeBuilder]
public partial struct GenericSingleStepBuilder
{
    [ConstructFor]
    static T InternalBuild<T>(T value) => value;
}
