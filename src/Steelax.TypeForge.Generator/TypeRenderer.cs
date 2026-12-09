using Microsoft.CodeAnalysis;

namespace Steelax.TypeForge.Generator;

/// <summary>Renders type symbols into fully-qualified C# text.</summary>
internal static class TypeRenderer
{
    private static readonly SymbolDisplayFormat FullyQualifiedFormatWithGenerics = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

    public static string Render(ITypeSymbol type, IReadOnlyDictionary<string, string>? substitutions = null)
    {
        var result = RenderCore(type, substitutions);

        // Preserve the "?" of a nullable reference type (e.g. string?) — the display format does not
        // emit it, but `= null` defaults require it in the #nullable-enabled generated code. Value
        // types (e.g. Nullable<int>) are never annotated here.
        return type.NullableAnnotation == NullableAnnotation.Annotated && type.IsReferenceType
            ? result + "?"
            : result;
    }

    private static string RenderCore(ITypeSymbol type, IReadOnlyDictionary<string, string>? substitutions = null) => type switch
    {
        ITypeParameterSymbol tp when substitutions is not null && substitutions.TryGetValue(tp.Name, out var sub) => sub,

        ITypeParameterSymbol tp => tp.Name,

        IArrayTypeSymbol array => Render(array.ElementType, substitutions) + "[]",

        INamedTypeSymbol named when named.IsTupleType =>
            "(" + string.Join(", ", named.TupleElements.Select(e => RenderTupleElement(e, substitutions))) + ")",

        INamedTypeSymbol named when named.IsGenericType =>
            RenderGeneric(named, substitutions),

        _ => type.ToDisplayString(FullyQualifiedFormatWithGenerics),
    };

    /// <summary>Renders one tuple element, keeping its name when it differs from the default
    /// <c>ItemN</c> name (e.g. <c>int X</c> in <c>(int X, int Y)</c>, but just <c>int</c> in
    /// <c>(int, int)</c>).</summary>
    private static string RenderTupleElement(IFieldSymbol element, IReadOnlyDictionary<string, string>? substitutions)
    {
        var rendered = Render(element.Type, substitutions);
        return element.CorrespondingTupleField is not null && element.Name != element.CorrespondingTupleField.Name
            ? rendered + " " + element.Name
            : rendered;
    }

    private static string RenderGeneric(INamedTypeSymbol named, IReadOnlyDictionary<string, string>? substitutions)
    {
        // A value-type nullable (Nullable<T>) is rendered with the "?" shorthand: int?, DateTime?.
        if (named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            return Render(named.TypeArguments[0], substitutions) + "?";
        }

        var baseName = BaseName(named);
        return baseName + "<" + string.Join(", ", named.TypeArguments.Select(a => Render(a, substitutions))) + ">";
    }

    private static string BaseName(INamedTypeSymbol named)
    {
        var container = named.ContainingType;
        if (container is not null)
        {
            return BaseName(container) + "." + named.Name;
        }

        var ns = named.ContainingNamespace;
        var nsText = ns is null || ns.IsGlobalNamespace ? "" : ns.ToDisplayString() + ".";
        return "global::" + nsText + named.Name;
    }
}
