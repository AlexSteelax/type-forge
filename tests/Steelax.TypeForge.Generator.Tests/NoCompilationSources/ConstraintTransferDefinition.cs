using Steelax.TypeForge;
using Steelax.TypeForge.Generator.Tests.Common;

namespace Steelax.TypeForge.Generator.Tests
{
    public class ConstraintBase;

    // Every constraint modifier must be transferred verbatim onto the generated where clauses:
    // struct, class, class?, notnull, unmanaged, new(), allows ref struct, plus nullable-base,
    // interface and naked-type-parameter constraints. `unmanaged` must not degrade to `struct`.
    [TypeForgeBuilder]
    public partial struct ConstraintTransferBuilder
    {
        [ConstructFor]
        [StepWith(0, "PickValue")]
        static int InternalBuild<
            TStruct,
            TClass,
            TClassQ,
            TNotnull,
            TUnmanaged,
            TNew,
            TAllows,
            TBase,
            TMapper>(
            [StepFor(0)] TStruct structValue,
            [StepFor(0)] TClass classValue,
            [StepFor(0)] TClassQ classQValue,
            [StepFor(0)] TNotnull notnullValue,
            [StepFor(0)] TUnmanaged unmanagedValue,
            [StepFor(0)] TNew newValue,
            [StepFor(0)] TAllows allowsValue,
            [StepFor(0)] TBase baseValue,
            [StepFor(0)] TMapper mapperValue)
            where TStruct : struct
            where TClass : class
            where TClassQ : class?
            where TNotnull : notnull
            where TUnmanaged : unmanaged
            where TNew : new()
            where TAllows : allows ref struct
            where TBase : ConstraintBase?
            where TMapper : IRestrictedStruct<TStruct>
        {
            return 0;
        }
    }
}
