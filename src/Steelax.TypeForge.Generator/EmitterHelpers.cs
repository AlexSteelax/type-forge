using System.CodeDom.Compiler;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Steelax.TypeForge.Generator;

/// <summary>Small text-building helpers shared by the emission methods. Kept apart from the
/// orchestrator so the IndentedTextWriter conversion stays localized.</summary>
internal static partial class TypeForgeEmitter
{
    private static void AppendTypeParamList(IndentedTextWriter writer, ImmutableArray<string> names)
    {
        if (names.Length > 0)
        {
            writer.Write('<');
            writer.Write(string.Join(", ", names));
            writer.Write('>');
        }
    }

    private static void AppendTypeArgList(IndentedTextWriter writer, ImmutableArray<string> names)
    {
        if (names.Length > 0)
        {
            writer.Write('<');
            writer.Write(string.Join(", ", names));
            writer.Write('>');
        }
    }

    private static void EmitParameterList(IndentedTextWriter writer, ImmutableArray<ParameterModel> parameters, IReadOnlyDictionary<string, string>? substitutions = null, bool includeDefaults = true)
    {
        for (var i = 0; i < parameters.Length; i++)
        {
            if (i > 0)
            {
                writer.Write(", ");
            }

            // A trailing array parameter without an explicit default becomes `params`, so callers can
            // pass it variadically (e.g. WithOutputContainers(Mp4, Matroska)). Only public methods get
            // it — the internal stage struct constructors are called by generated code with the array.
            if (includeDefaults &&
                i == parameters.Length - 1 &&
                parameters[i].Type is IArrayTypeSymbol &&
                parameters[i].DefaultValue is null)
            {
                writer.Write("params ");
            }

            writer.Write(TypeRenderer.Render(parameters[i].Type, substitutions));
            writer.Write(' ');
            writer.Write(parameters[i].Name);

            // Defaults are copied only onto the generated public stage/terminal methods, where callers
            // may omit the argument; the internal stage struct constructors are called by generated
            // code with explicit arguments, so defaults there would be meaningless noise.
            if (includeDefaults && parameters[i].DefaultValue is not null)
            {
                writer.Write(" = ");
                writer.Write(parameters[i].DefaultValue);
            }
        }
    }

    private static string[] NameArgs(string[] fieldRefs, ImmutableArray<ParameterModel> parameters)
        => fieldRefs.Concat(parameters.Select(static p => p.Name)).ToArray();

    private static string[] PresetArgs(string[] fieldRefs, ImmutableArray<ParameterModel> parameters)
        => fieldRefs.Concat(parameters.Select(static p => p.PresetValue ?? p.Name)).ToArray();

    /// <summary>The <c>partial</c>-qualified type keyword for the builder declaration.</summary>
    private static string TypeKeyword(BuilderTypeKind kind) => kind switch
    {
        BuilderTypeKind.Class => "partial class",
        BuilderTypeKind.Struct => "partial struct",
        BuilderTypeKind.Record => "partial record",
        BuilderTypeKind.RecordStruct => "partial record struct",
        BuilderTypeKind.RefStruct => "ref partial struct",
        _ => "partial struct"
    };

    private static string BuildStructReference(TypeForgeEmitContext ctx)
    {
        var structRef = ctx.Model.StructName;
        if (ctx.StructTypeParameterNames.Length > 0)
        {
            structRef += "<" + string.Join(", ", ctx.StructTypeParameterNames) + ">";
        }

        return structRef;
    }

    /// <summary>The receiver for the terminal <c>Build</c> call: the carried builder instance for an
    /// instance method, or the struct type reference for a static one.</summary>
    private static string BuildTargetExpression(TypeForgeEmitContext ctx, BuildMethodModel build)
    {
        var structRef = ctx.Model.StructName + (ctx.StructTypeParameterNames.Length > 0
            ? "<" + string.Join(", ", ctx.StructTypeParameterNames) + ">"
            : "");

        return build.IsStatic ? structRef + "." + build.BuildMethodName : "_builder." + build.BuildMethodName;
    }

    /// <summary>Closes an open generic preset (e.g. <c>DefaultHasher&lt;&gt;</c>) by matching the
    /// constraint interface of the owning type parameter (e.g. <c>IHashProvider&lt;TKey&gt;</c>).</summary>
    private static string ClosePreset(ITypeSymbol preset, TypeParamModel tp)
    {
        if (preset is not INamedTypeSymbol named || !named.IsGenericType)
        {
            return TypeRenderer.Render(preset);
        }

        if (tp.Symbol is not ITypeParameterSymbol typeParameter)
        {
            return TypeRenderer.Render(preset);
        }

        var originalDefinition = named.OriginalDefinition;

        foreach (var constraint in typeParameter.ConstraintTypes)
        {
            if (constraint is not INamedTypeSymbol constraintNamed || !constraintNamed.IsGenericType)
            {
                continue;
            }

            var presetInterfaces = originalDefinition.AllInterfaces
                .Append(originalDefinition)
                .Where(i => i.TypeArguments.Length == constraintNamed.TypeArguments.Length);

            foreach (var iface in presetInterfaces)
            {
                if (!SymbolEqualityComparer.Default.Equals(iface.OriginalDefinition, constraintNamed.OriginalDefinition))
                {
                    continue;
                }

                var args = new ITypeSymbol[named.TypeParameters.Length];

                for (var i = 0; i < named.TypeParameters.Length; i++)
                {
                    var presetParam = named.TypeParameters[i];

                    var position = -1;
                    for (var j = 0; j < iface.TypeArguments.Length; j++)
                    {
                        if (SymbolEqualityComparer.Default.Equals(iface.TypeArguments[j], presetParam))
                        {
                            position = j;
                            break;
                        }
                    }

                    args[i] = position >= 0 ? constraintNamed.TypeArguments[position] : presetParam;
                }

                return TypeRenderer.Render(named.OriginalDefinition.Construct(args));
            }
        }

        return TypeRenderer.Render(preset);
    }

    internal static string? BuildWhereClause(TypeParamModel tp)
    {
        if (tp.Symbol is not ITypeParameterSymbol symbol)
        {
            return null;
        }

        return BuildWhereClause(symbol);
    }

    internal static string? BuildWhereClause(ITypeParameterSymbol symbol)
    {
        var parts = new List<string>(4);

        // The special constraints are mutually exclusive (CS0449); `unmanaged` also reports
        // HasValueTypeConstraint, so it must win over `struct`. `class?` is distinguished from `class`
        // by the reference-type nullability annotation, and `new()` / `allows ref struct` go last.
        if (symbol.HasUnmanagedTypeConstraint)
        {
            parts.Add("unmanaged");
        }
        else if (symbol.HasValueTypeConstraint)
        {
            parts.Add("struct");
        }
        else if (symbol.HasReferenceTypeConstraint)
        {
            parts.Add(symbol.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated ? "class?" : "class");
        }
        else if (symbol.HasNotNullConstraint)
        {
            parts.Add("notnull");
        }

        foreach (var constraint in symbol.ConstraintTypes)
        {
            parts.Add(TypeRenderer.Render(constraint));
        }

        if (symbol.HasConstructorConstraint)
        {
            parts.Add("new()");
        }

        if (symbol.AllowsRefLikeType)
        {
            parts.Add("allows ref struct");
        }

        return parts.Count == 0 ? null : $"where {symbol.Name} : {string.Join(", ", parts)}";
    }
}
