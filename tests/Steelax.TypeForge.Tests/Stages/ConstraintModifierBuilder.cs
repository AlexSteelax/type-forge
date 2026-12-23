using Steelax.TypeForge.Tests.Common;

namespace Steelax.TypeForge.Tests.Stages;

/// <summary>
///     Constraint modifiers on chain generics must be transferred verbatim onto the generated where
///     clauses (<c>unmanaged</c> must not degrade to <c>struct</c>, <c>new()</c> must be kept last,
///     <c>class</c> must stay non-nullable) — otherwise the generated code fails to compile or the
///     semantics silently change.
/// </summary>
[TypeForgeBuilder]
public partial struct ConstraintModifierBuilder
{
    [ConstructFor]
    [StepWith(0, "PickKey")]
    static string InternalBuild<TKey, TFactory, TRef>(
        [StepFor(0)] TKey key,
        [StepFor(0)] TFactory factory,
        [StepFor(0)] TRef reference)
        where TKey : unmanaged
        where TFactory : new()
        where TRef : class
    {
        return reference + ":" + key + ":" + new TFactory();
    }
}
