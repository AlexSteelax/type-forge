using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Steelax.TypeForge.Generator;

/// <summary>The resolved type model of a typed fluent builder produced by the generator.</summary>
internal sealed record BuilderModel(
    string StructName,
    string? Namespace,
    ImmutableArray<ContainingTypeModel> ContainingTypes,
    INamedTypeSymbol BuilderSymbol,
    ImmutableArray<ITypeParameterSymbol> StructTypeParameters,
    BuilderTypeKind TypeKind,
    bool IsFactory,
    ImmutableArray<StageModel> Stages,
    ImmutableArray<BuildMethodModel> BuildMethods)
{
    /// <summary>The generated file hint name: <c>TypeForge.{namespace}.{type path}.g.cs</c>, where each
    /// generic type in the path (every containing type and the builder itself) carries a
    /// <c>-{arity}</c> suffix. C# allows same-named types of different generic arity in one namespace,
    /// so limiting the suffix to the builder alone would collide for nested builders — the per-type
    /// arity keeps every hint name unique.</summary>
    public string HintName
    {
        get
        {
            var parts = new List<string>();

            if (Namespace is not null)
            {
                parts.Add(Namespace);
            }

            foreach (var containing in ContainingTypes)
            {
                parts.Add(TypePathSegment(containing.Symbol.Name, containing.Symbol.TypeParameters.Length));
            }

            parts.Add(TypePathSegment(StructName, StructTypeParameters.Length));

            return "TypeForge." + string.Join(".", parts) + ".g.cs";
        }
    }

    private static string TypePathSegment(string name, int arity)
        => arity > 0 ? name + "-" + arity : name;
}

/// <summary>One type in the nesting chain of a <c>[TypeForgeBuilder]</c> builder. The generated partial
/// re-declares the whole chain (with matching kind, accessibility and generic arity) so the builder
/// partial can be added inside it.</summary>
internal sealed record ContainingTypeModel(INamedTypeSymbol Symbol);

/// <summary>The declaration shape of the builder type, used to emit the matching <c>partial</c> declaration.</summary>
internal enum BuilderTypeKind
{
    Class,
    Struct,
    Record,
    RecordStruct,
    RefStruct
}

/// <summary>A single step of the fluent chain. An explicit <c>uint</c> order maps to
/// <c>Stage{order}Args</c> (order <c>0</c> is emitted as <c>StageArgs</c>); <see cref="Order"/> of
/// <c>null</c> is the single terminal build stage used when no explicit stages are declared. The
/// maximum-order stage is the terminal build stage; it produces the <see cref="BuildMethodModel"/>s
/// instead of a stage type, and its parameters are the build arguments (they include every parameter
/// without <c>[StepFor]</c>).</summary>
internal sealed record StageModel(
    uint? Order,
    string Name,
    bool IsBuild,
    ImmutableArray<TypeParamModel> IntroducedTypeParameters,
    ImmutableArray<ParameterModel> Parameters);

/// <summary>A generic parameter introduced by a stage. If <see cref="PresetType"/> is non-null the
/// stage splits into two transitions: one with a free generic, one substituting the preset type.</summary>
internal sealed record TypeParamModel(
    string Name,
    ITypeSymbol Symbol,
    ITypeSymbol? PresetType);

/// <summary>A terminal build path produced from one <c>[ConstructFor]</c> method. The generator calls
/// the user-provided build method (<see cref="BuildMethodModel.BuildMethodName"/>) with the
/// declaration-order generics and parameters. When any of the method's own generic parameters carries
/// <c>[Preset]</c>, two terminal methods are emitted: one with the free generic, and one
/// substituting the preset type.</summary>
internal sealed record BuildMethodModel(
    string MethodName,
    string BuildMethodName,
    bool IsStatic,
    ITypeSymbol ReturnType,
    ImmutableArray<TypeParamModel> MethodTypeParameters,
    ImmutableArray<ParameterModel> BuildParameters,
    ImmutableArray<string> InvocationTypeArguments,
    ImmutableArray<string> InvocationArguments);

internal sealed record ParameterModel(string Name, ITypeSymbol Type, string? DefaultValue = null, string? PresetValue = null);

/// <summary>The outcome of analyzing one builder: the model (if any) plus reported diagnostics.</summary>
internal sealed record TypeForgeResult(BuilderModel? Model, ImmutableArray<Diagnostic> Diagnostics);