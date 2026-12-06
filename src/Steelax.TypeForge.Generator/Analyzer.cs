using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Steelax.TypeForge.Generator;

/// <summary>Builds the <see cref="BuilderModel"/> from a <c>[TypeForgeBuilder]</c> struct and its
/// <c>[ConstructFor]</c> build methods.</summary>
internal static class TypeForgeAnalyzer
{
    private const string ConstructForAttr = "ConstructForAttribute";
    private const string StepForAttr = "StepForAttribute";
    private const string StepWithAttr = "StepWithAttribute";
    private const string PresetAttr = "PresetAttribute";

    public const string BuilderAttributeFullyQualified = "Steelax.TypeForge.TypeForgeBuilderAttribute";

    public static TypeForgeResult Analyze(INamedTypeSymbol builder, CancellationToken cancellationToken)
    {
        var diagnostics = new List<Diagnostic>();

        var constructMethods = builder.GetMembers()
            .OfType<IMethodSymbol>()
            .Where(static m => GetAttr(m, ConstructForAttr) is not null)
            .ToArray();

        if (constructMethods.Length == 0)
        {
            return new TypeForgeResult(null, []);
        }

        var primaries = constructMethods.Where(static m => !GetConstructForInherit(m)).ToArray();
        var inheritors = constructMethods.Where(GetConstructForInherit).ToArray();

        if (primaries.Length == 0)
        {
            diagnostics.Add(Diagnostic.Create(
                NoPrimaryConstructForDescriptor,
                constructMethods[0].Locations.Length > 0 ? constructMethods[0].Locations[0] : null,
                builder.Name));

            return new TypeForgeResult(null, diagnostics.ToImmutableArray());
        }

        if (primaries.Length > 1)
        {
            foreach (var extra in primaries.Skip(1))
            {
                diagnostics.Add(Diagnostic.Create(
                    MultiplePrimaryConstructForDescriptor,
                    extra.Locations.Length > 0 ? extra.Locations[0] : null,
                    extra.Name,
                    builder.Name));
            }

            return new TypeForgeResult(null, diagnostics.ToImmutableArray());
        }

        var primary = primaries[0];

        var stepNames = CollectStepNames(primary);

        // Parameters without [StepFor] form the trailing "undefined" stage (order = max explicit + 1);
        // parameters tagged with [StepFor(n)] belong to Stage{n}Args (n == 0 is emitted as StageArgs).
        var parameterByOrder = primary.Parameters
            .Select(p => (Parameter: p, Order: GetStepForOrder(p)))
            .Where(static x => x.Order is not null)
            .GroupBy(static x => x.Order!.Value)
            .ToDictionary(static g => g.Key, static g => g.Select(static x => x.Parameter).ToArray());

        var nonStepForParameters = primary.Parameters
            .Where(static p => GetStepForOrder(p) is null)
            .ToArray();

        var stageOrders = parameterByOrder.Keys
            .Concat(stepNames.Keys)
            .Distinct()
            .OrderBy(static o => o)
            .ToArray();

        uint? buildOrder = stageOrders.Length == 0 ? null : stageOrders[stageOrders.Length - 1];

        // Validate [StepWith]: every [StepWith(order)] must match a [StepFor(order)] — a parameter or a
        // generic declaring that exact order. An unmatched order (including the trailing "undefined"
        // stage, whose name is derived) is an error (TFG0001) and the name is ignored. The
        // trailing "undefined" stage sits one order above the max [StepFor] order.
        var ordersDefinedByGenerics = new HashSet<uint>(primary.TypeParameters
            .Select(GetGenericStepForOrder)
            .Where(static o => o is not null)
            .Select(static o => o!.Value));

        foreach (var pair in stepNames.ToArray())
        {
            var order = pair.Key;
            var name = pair.Value;

            if (parameterByOrder.ContainsKey(order) || ordersDefinedByGenerics.Contains(order))
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                UndefinedStepWithDescriptor,
                primary.Locations.Length > 0 ? primary.Locations[0] : null,
                name,
                order));

            stepNames.Remove(order);
        }

        // Recompute orders after dropping undefined names.
        stageOrders = parameterByOrder.Keys
            .Concat(stepNames.Keys)
            .Distinct()
            .OrderBy(static o => o)
            .ToArray();

        buildOrder = stageOrders.Length == 0 ? null : stageOrders[stageOrders.Length - 1];

        // The trailing "undefined" stage (parameters without [StepFor]) sits one order above the max
        // [StepFor] order; by default it is the terminal build stage.
        uint? maxStepForOrder = null;
        foreach (var order in parameterByOrder.Keys.Concat(ordersDefinedByGenerics))
        {
            if (maxStepForOrder is null || order > maxStepForOrder)
            {
                maxStepForOrder = order;
            }
        }

        uint? nonStepForOrder = null;

        if (nonStepForParameters.Length > 0 && stageOrders.Length > 0)
        {
            nonStepForOrder = maxStepForOrder.HasValue
                ? maxStepForOrder.Value + 1
                : stageOrders[stageOrders.Length - 1] + 1;
        }

        // The terminal build stage is the trailing "undefined" stage (or the max explicit order when
        // there are no non-[StepFor] parameters).
        uint? effectiveTerminalOrder = nonStepForOrder ?? buildOrder;

        var known = new HashSet<string>(builder.TypeParameters.Select(static tp => tp.Name), StringComparer.Ordinal);

        var stages = new List<StageModel>(stageOrders.Length + 1);

        if (stageOrders.Length == 0)
        {
            // No explicit stages: the whole signature is a single terminal build stage emitted
            // directly on the struct. All parameters are its arguments; all generics it mentions
            // are introduced by it.
            var mentioned = new List<string>();
            foreach (var p in primary.Parameters)
            {
                CollectTypeParameterNames(p.Type, mentioned);
            }

            var introduced = new List<TypeParamModel>();
            foreach (var name in mentioned)
            {
                if (known.Contains(name))
                {
                    continue;
                }

                known.Add(name);
                var tp = primary.TypeParameters.FirstOrDefault(t => t.Name == name);
                if (tp is not null)
                {
                    introduced.Add(BuildTypeParam(tp, primary, builder, diagnostics));
                }
            }

            var singleStageName = DeriveStageName(null, primary.Parameters.Select(static p => p.Name).ToArray(), introduced.ToImmutableArray(), stepNames);

            stages.Add(new StageModel(
                null,
                singleStageName,
                true,
                introduced.ToImmutableArray(),
                primary.Parameters.Select(p => new ParameterModel(p.Name, p.Type, GetDefaultValue(p))).ToImmutableArray()));
        }
        else
        {
            // Process explicit stages in ascending order. They never carry the non-[StepFor] params,
            // which belong to the trailing "undefined" stage. An order without [StepFor] members that
            // equals the trailing order is just the trailing stage's name and is consumed by it.
            foreach (var order in stageOrders)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!parameterByOrder.ContainsKey(order) && !ordersDefinedByGenerics.Contains(order) && order == nonStepForOrder)
                {
                    continue;
                }

                var stageParameters = parameterByOrder.TryGetValue(order, out var ps) ? ps : [];
                var introduced = new List<TypeParamModel>();

                // 1) Generic parameters explicitly tagged with this stage.
                foreach (var tp in primary.TypeParameters)
                {
                    if (known.Contains(tp.Name))
                    {
                        continue;
                    }

                    var tpOrder = GetGenericStepForOrder(tp);
                    if (tpOrder != order)
                    {
                        continue;
                    }

                    known.Add(tp.Name);
                    introduced.Add(BuildTypeParam(tp, primary, builder, diagnostics));
                }

                // 2) Generic parameters implicitly introduced by their first mention in this stage's
                //    parameter types (in first-appearance order).
                var mentioned = new List<string>();
                foreach (var p in stageParameters)
                {
                    CollectTypeParameterNames(p.Type, mentioned);
                }

                foreach (var name in mentioned)
                {
                    if (known.Contains(name))
                    {
                        continue;
                    }

                    known.Add(name);
                    var tp = primary.TypeParameters.FirstOrDefault(t => t.Name == name);
                    if (tp is not null)
                    {
                        introduced.Add(BuildTypeParam(tp, primary, builder, diagnostics));
                    }
                }

                var orderParameters = stageParameters
                    .Select(p => new ParameterModel(p.Name, p.Type, GetDefaultValue(p), GetPresetParam(p, builder, diagnostics)))
                    .ToImmutableArray();

                stages.Add(new StageModel(
                    order,
                    DeriveStageName(order, orderParameters.Select(static p => p.Name).ToArray(), introduced.ToImmutableArray(), stepNames),
                    order == effectiveTerminalOrder,
                    introduced.ToImmutableArray(),
                    orderParameters));
            }

            // The trailing "undefined" stage: the non-[StepFor] parameters, the terminal build stage
            // (e.g. ...Accumulate(...).LeftOptions(left, options)).
            if (nonStepForOrder is uint trailingOrder)
            {
                var trailingParameters = nonStepForParameters
                    .Select(p => new ParameterModel(p.Name, p.Type, GetDefaultValue(p)))
                    .ToList();

                var mentioned = new List<string>();
                foreach (var p in nonStepForParameters)
                {
                    CollectTypeParameterNames(p.Type, mentioned);
                }

                var introduced = new List<TypeParamModel>();
                foreach (var name in mentioned)
                {
                    if (known.Contains(name))
                    {
                        continue;
                    }

                    known.Add(name);
                    var tp = primary.TypeParameters.FirstOrDefault(t => t.Name == name);
                    if (tp is not null)
                    {
                        introduced.Add(BuildTypeParam(tp, primary, builder, diagnostics));
                    }
                }

                var trailingName = DeriveStageName(trailingOrder, nonStepForParameters.Select(static p => p.Name).ToArray(), introduced.ToImmutableArray(), stepNames);

                stages.Add(new StageModel(
                    trailingOrder,
                    trailingName,
                    true,
                    introduced.ToImmutableArray(),
                    trailingParameters.ToImmutableArray()));
            }
        }

        ValidateInheritedMethods(inheritors, stages, primary, diagnostics);

        var buildMethods = constructMethods
            .Select(m => BuildBuildMethod(m, stages, builder, diagnostics))
            .ToImmutableArray();

        var model = new BuilderModel(
            builder.Name,
            builder.ContainingNamespace?.IsGlobalNamespace == true ? null : builder.ContainingNamespace?.ToDisplayString(),
            builder,
            builder.TypeParameters,
            ClassifyBuilderKind(builder),
            stages.ToImmutableArray(),
            buildMethods);

        return new TypeForgeResult(model, diagnostics.ToImmutableArray());
    }

    private static BuilderTypeKind ClassifyBuilderKind(INamedTypeSymbol builder)
    {
        if (builder.IsRefLikeType)
        {
            return BuilderTypeKind.RefStruct;
        }

        if (builder.IsRecord)
        {
            return builder.TypeKind == TypeKind.Struct ? BuilderTypeKind.RecordStruct : BuilderTypeKind.Record;
        }

        return builder.TypeKind == TypeKind.Class ? BuilderTypeKind.Class : BuilderTypeKind.Struct;
    }

    /// <summary>Validates every <c>[ConstructFor(inherit = true)]</c> method: <c>[StepWith]</c> and
    /// <c>[StepFor]</c> are forbidden, and a <c>[Preset]</c> on a generic declared by the primary is
    /// forbidden. The method must also declare every chain member (stage parameter and stage generic) of
    /// the primary by name.</summary>
    private static void ValidateInheritedMethods(
        IEnumerable<IMethodSymbol> inheritors,
        IEnumerable<StageModel> stages,
        IMethodSymbol primary,
        List<Diagnostic> diagnostics)
    {
        var inheritorList = inheritors.ToArray();

        if (inheritorList.Length == 0)
        {
            return;
        }

        var chainFieldModels = stages
            .Where(static s => !s.IsBuild)
            .SelectMany(static s => s.Parameters)
            .ToArray();

        var chainGenericModels = stages
            .Where(static s => !s.IsBuild)
            .SelectMany(static s => s.IntroducedTypeParameters)
            .ToArray();

        var chainFieldNames = new HashSet<string>(chainFieldModels.Select(static p => p.Name), StringComparer.Ordinal);

        var chainGenericNames = new HashSet<string>(chainGenericModels.Select(static tp => tp.Name), StringComparer.Ordinal);

        var primaryTypeParamNames = new HashSet<string>(primary.TypeParameters.Select(static tp => tp.Name), StringComparer.Ordinal);

        foreach (var method in inheritorList)
        {
            if (GetAttr(method, StepWithAttr) is not null)
            {
                diagnostics.Add(Diagnostic.Create(
                    InheritedMarkupDescriptor,
                    method.Locations.Length > 0 ? method.Locations[0] : null,
                    method.Name,
                    "[StepWith]"));
            }

            foreach (var parameter in method.Parameters)
            {
                if (GetStepForOrder(parameter) is not null)
                {
                    diagnostics.Add(Diagnostic.Create(
                        InheritedMarkupDescriptor,
                        parameter.Locations.Length > 0 ? parameter.Locations[0] : null,
                        method.Name,
                        "[StepFor]"));
                }
            }

            foreach (var typeParameter in method.TypeParameters)
            {
                if (GetGenericStepForOrder(typeParameter) is not null)
                {
                    diagnostics.Add(Diagnostic.Create(
                        InheritedMarkupDescriptor,
                        typeParameter.Locations.Length > 0 ? typeParameter.Locations[0] : null,
                        method.Name,
                        "[StepFor]"));
                }

                if (GetAttr(typeParameter, PresetAttr) is not null && primaryTypeParamNames.Contains(typeParameter.Name))
                {
                    diagnostics.Add(Diagnostic.Create(
                        InheritedMarkupDescriptor,
                        typeParameter.Locations.Length > 0 ? typeParameter.Locations[0] : null,
                        method.Name,
                        "[Preset]"));
                }
            }

            var parameterNames = new HashSet<string>(method.Parameters.Select(static p => p.Name), StringComparer.Ordinal);

            foreach (var name in chainFieldNames)
            {
                if (!parameterNames.Contains(name))
                {
                    diagnostics.Add(Diagnostic.Create(
                        MissingChainMemberDescriptor,
                        method.Locations.Length > 0 ? method.Locations[0] : null,
                        method.Name,
                        name));
                }
            }

            var typeParameterNames = new HashSet<string>(method.TypeParameters.Select(static tp => tp.Name), StringComparer.Ordinal);

            foreach (var name in chainGenericNames)
            {
                if (!typeParameterNames.Contains(name))
                {
                    diagnostics.Add(Diagnostic.Create(
                        MissingChainMemberDescriptor,
                        method.Locations.Length > 0 ? method.Locations[0] : null,
                        method.Name,
                        name));
                }
            }

            // Every [StepFor]-marked chain member must also match the primary exactly by type: a
            // parameter by its type, a generic by its constraints. Otherwise the generated call would
            // fail to compile deep inside the generated code.
            foreach (var chainField in chainFieldModels)
            {
                var parameter = method.Parameters.FirstOrDefault(p => p.Name == chainField.Name);
                if (parameter is null || TypeRenderer.Render(parameter.Type) == TypeRenderer.Render(chainField.Type))
                {
                    continue;
                }

                diagnostics.Add(Diagnostic.Create(
                    ChainMemberMismatchDescriptor,
                    parameter.Locations.Length > 0 ? parameter.Locations[0] : null,
                    method.Name,
                    chainField.Name));
            }

            foreach (var chainGeneric in chainGenericModels)
            {
                var typeParameter = method.TypeParameters.FirstOrDefault(tp => tp.Name == chainGeneric.Name);
                if (typeParameter is null || ConstraintSignature(typeParameter) == ConstraintSignature((ITypeParameterSymbol)chainGeneric.Symbol))
                {
                    continue;
                }

                diagnostics.Add(Diagnostic.Create(
                    ChainMemberMismatchDescriptor,
                    typeParameter.Locations.Length > 0 ? typeParameter.Locations[0] : null,
                    method.Name,
                    chainGeneric.Name));
            }
        }
    }

    /// <summary>A canonical text of a type parameter's constraints, used to require inherited chain
    /// generics to match the primary exactly.</summary>
    private static string ConstraintSignature(ITypeParameterSymbol tp)
    {
        var parts = new List<string>();

        if (tp.HasReferenceTypeConstraint) parts.Add("class");
        if (tp.HasValueTypeConstraint) parts.Add("struct");
        if (tp.HasUnmanagedTypeConstraint) parts.Add("unmanaged");
        if (tp.HasNotNullConstraint) parts.Add("notnull");
        if (tp.HasConstructorConstraint) parts.Add("new()");

        foreach (var constraint in tp.ConstraintTypes)
        {
            parts.Add(TypeRenderer.Render(constraint));
        }

        return string.Join(",", parts);
    }

    private static bool GetConstructForInherit(IMethodSymbol method)
    {
        var attr = GetAttr(method, ConstructForAttr);

        if (attr is null)
        {
            return false;
        }

        foreach (var pair in attr.NamedArguments)
        {
            if (pair.Key == "inherit" && pair.Value.Value is bool b)
            {
                return b;
            }
        }

        if (attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is bool first)
        {
            return first;
        }

        return false;
    }

    private static BuildMethodModel BuildBuildMethod(
        IMethodSymbol method,
        IReadOnlyList<StageModel> stages,
        INamedTypeSymbol builder,
        List<Diagnostic> diagnostics)
    {
        // The terminal method is named after the [ConstructFor] method itself. Exception: a single
        // terminal build stage on the struct would collide with the user's method, so it keeps the
        // derived stage name.
        var buildStageName = stages.Count == 1 && stages[0].IsBuild
            ? stages[0].Name
            : method.Name;

        var fieldNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in stages.Where(static s => !s.IsBuild).SelectMany(static s => s.Parameters))
        {
            fieldNames.Add(field.Name);
        }

        var known = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tp in stages.Where(static s => !s.IsBuild).SelectMany(static s => s.IntroducedTypeParameters))
        {
            known.Add(tp.Name);
        }

        var newTypeParameters = method.TypeParameters
            .Where(tp => !known.Contains(tp.Name))
            .Select(tp => BuildTypeParam(tp, method, builder, diagnostics))
            .ToImmutableArray();

        var invocationTypeArguments = method.TypeParameters
            .Select(static tp => tp.Name)
            .ToImmutableArray();

        var buildParameters = method.Parameters
            .Where(p => !fieldNames.Contains(p.Name))
            .Select(p => new ParameterModel(p.Name, p.Type, GetDefaultValue(p)))
            .ToImmutableArray();

        var invocationArguments = method.Parameters
            .Select(p => fieldNames.Contains(p.Name) ? "_" + p.Name : p.Name)
            .ToImmutableArray();

        return new BuildMethodModel(
            buildStageName,
            method.Name,
            method.IsStatic,
            method.ReturnType,
            newTypeParameters,
            buildParameters,
            invocationTypeArguments,
            invocationArguments);
    }

    /// <summary>Derives a stage method name: explicit <c>[StepWith]</c> wins, otherwise the parameter
    /// names are pascal-cased and concatenated; if there are none, the introduced generic names are used
    /// (leading <c>T</c> stripped).</summary>
    private static string DeriveStageName(
        uint? order,
        string[] parameterNames,
        ImmutableArray<TypeParamModel> introduced,
        IReadOnlyDictionary<uint, string> stepNames)
    {
        if (order is not null && stepNames.TryGetValue(order.Value, out var custom))
        {
            return custom;
        }

        var fromParameters = string.Concat(parameterNames.Select(Pascal));
        if (fromParameters.Length > 0)
        {
            return fromParameters;
        }

        var fromGenerics = string.Concat(introduced.Select(static tp => Pascal(StripTypeParamPrefix(tp.Name))));
        return fromGenerics.Length > 0 ? fromGenerics : "Next";
    }

    private static string Pascal(string name) =>
        name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name.Substring(1);

    private static string StripTypeParamPrefix(string name) =>
        name.Length > 1 && name[0] == 'T' ? name.Substring(1) : name;

    private static TypeParamModel BuildTypeParam(ITypeParameterSymbol tp, IMethodSymbol contextMethod, INamedTypeSymbol builder, List<Diagnostic> diagnostics)
    {
        var presetAttr = GetAttr(tp, PresetAttr);
        ITypeSymbol? preset = null;

        // [Preset]: a typeof(...) target is used as-is (an open generic is closed by its constraint
        // interface); a string target closes the type from the factory's return type.
        if (presetAttr is not null && presetAttr.ConstructorArguments.Length > 0)
        {
            preset = presetAttr.ConstructorArguments[0].Value switch
            {
                ITypeSymbol type => type,
                string targetName => ResolvePresetType(tp, targetName, contextMethod, builder, diagnostics),
                _ => null,
            };
        }

        return new TypeParamModel(tp.Name, tp, preset);
    }

    /// <summary>Closes a generic parameter from a <c>[Preset]</c> factory's return type: the factory's
    /// own generic parameters are replaced by the context method's same-named ones, so e.g.
    /// <c>DefaultHasher&lt;TKey&gt; GetDefaultHasher()</c> closes <c>THasher</c> to
    /// <c>DefaultHasher&lt;TKey&gt;</c>.</summary>
    private static ITypeSymbol? ResolvePresetType(ITypeParameterSymbol tp, string targetName, IMethodSymbol contextMethod, INamedTypeSymbol builder, List<Diagnostic> diagnostics)
    {
        var method = builder.GetMembers(targetName).OfType<IMethodSymbol>().FirstOrDefault(m => m.Parameters.Length == 0);

        if (method is null)
        {
            diagnostics.Add(Diagnostic.Create(
                PresetTargetNotFoundDescriptor,
                tp.Locations.Length > 0 ? tp.Locations[0] : null,
                targetName,
                builder.Name));

            return null;
        }

        var map = new Dictionary<string, ITypeSymbol>(StringComparer.Ordinal);
        foreach (var factoryTp in method.TypeParameters)
        {
            var contextTp = contextMethod.TypeParameters.FirstOrDefault(t => t.Name == factoryTp.Name);
            if (contextTp is not null)
            {
                map[factoryTp.Name] = contextTp;
            }
        }

        var closed = RewriteTypeParams(method.ReturnType, map);

        if (closed is null)
        {
            diagnostics.Add(Diagnostic.Create(
                PresetTargetNotFoundDescriptor,
                tp.Locations.Length > 0 ? tp.Locations[0] : null,
                targetName,
                builder.Name));

            return null;
        }

        return closed;
    }

    private static ITypeSymbol? RewriteTypeParams(ITypeSymbol type, IReadOnlyDictionary<string, ITypeSymbol> map)
    {
        switch (type)
        {
            case ITypeParameterSymbol tp when map.TryGetValue(tp.Name, out var sub):
                return sub;

            case ITypeParameterSymbol:
                return null;

            case IArrayTypeSymbol array:
                return RewriteTypeParams(array.ElementType, map) is null ? null : type;

            case INamedTypeSymbol named when named.IsGenericType:
                var args = new ITypeSymbol[named.TypeArguments.Length];
                for (var i = 0; i < args.Length; i++)
                {
                    var rewritten = RewriteTypeParams(named.TypeArguments[i], map);
                    if (rewritten is null)
                    {
                        return null;
                    }

                    args[i] = rewritten;
                }

                return named.OriginalDefinition.Construct(args);

            default:
                return type;
        }
    }

    private static Dictionary<uint, string> CollectStepNames(IMethodSymbol method)
    {
        var names = new Dictionary<uint, string>();

        foreach (var attr in method.GetAttributes())
        {
            if (attr.AttributeClass?.Name != StepWithAttr)
            {
                continue;
            }

            var order = GetUIntArgument(attr) ?? 0;
            var name = attr.ConstructorArguments.Length > 1 && attr.ConstructorArguments[1].Value is string s ? s : null;

            if (name is not null)
            {
                names[order] = name;
            }
        }

        return names;
    }

    private static uint? GetStepForOrder(ISymbol symbol)
    {
        var attr = GetAttr(symbol, StepForAttr);
        return attr is null ? null : GetUIntArgument(attr);
    }

    private static uint? GetGenericStepForOrder(ITypeParameterSymbol tp)
    {
        var attr = GetAttr(tp, StepForAttr);
        return attr is null ? null : GetUIntArgument(attr);
    }

    private static uint? GetUIntArgument(AttributeData attr)
    {
        if (attr.ConstructorArguments.Length == 0)
        {
            return null;
        }

        var value = attr.ConstructorArguments[0].Value;
        return value switch
        {
            uint u => u,
            int i when i >= 0 => (uint)i,
            long l when l >= 0 => (uint)l,
            ushort s => (uint)s,
            _ => null
        };
    }

    private static void CollectTypeParameterNames(ITypeSymbol type, List<string> into)
    {
        switch (type)
        {
            case ITypeParameterSymbol tp:
                if (!into.Contains(tp.Name))
                {
                    into.Add(tp.Name);
                }

                break;

            case IArrayTypeSymbol array:
                CollectTypeParameterNames(array.ElementType, into);
                break;

            case INamedTypeSymbol named:
                foreach (var arg in named.TypeArguments)
                {
                    CollectTypeParameterNames(arg, into);
                }

                break;

            default:
                break;
        }
    }

    private static AttributeData? GetAttr(ISymbol symbol, string name) =>
        symbol.GetAttributes().FirstOrDefault(a => a.AttributeClass?.Name == name);

    /// <summary>Returns the default value literal text of a parameter, or <c>null</c> when the parameter
    /// has no default. The user's expression is copied verbatim, so the compiler keeps the defaults
    /// correctly placed (they must be trailing in the user's method anyway).</summary>
    private static string? GetDefaultValue(IParameterSymbol p)
    {
        if (!p.HasExplicitDefaultValue)
        {
            return null;
        }

        return p.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is ParameterSyntax syntax &&
            syntax.Default?.Value is { } value
            ? value.ToString()
            : null;
    }

    /// <summary>Resolves a <c>[Preset]</c> on a <c>[StepFor]</c> parameter: the preset variant of the
    /// transition substitutes the named builder member for the argument. The member may be a
    /// <c>const</c>/<c>static readonly</c>/instance <c>readonly</c> field (referenced by name), or a
    /// parameterless <c>static</c>/instance method (invoked, so the default can be dynamic).</summary>
    private static string? GetPresetParam(IParameterSymbol p, INamedTypeSymbol builder, List<Diagnostic> diagnostics)
    {
        var attr = GetAttr(p, PresetAttr);

        if (attr is null || attr.ConstructorArguments.Length == 0)
        {
            return null;
        }

        // A typeof(...) target cannot provide a value for a parameter — only close a generic.
        if (attr.ConstructorArguments[0].Value is not string targetName)
        {
            diagnostics.Add(Diagnostic.Create(
                PresetTypeOnParameterDescriptor,
                p.Locations.Length > 0 ? p.Locations[0] : null));

            return null;
        }

        if (p.HasExplicitDefaultValue)
        {
            diagnostics.Add(Diagnostic.Create(
                PresetWithDefaultDescriptor,
                p.Locations.Length > 0 ? p.Locations[0] : null,
                targetName));

            return null;
        }

        var field = builder.GetMembers(targetName).OfType<IFieldSymbol>().FirstOrDefault();

        if (field is not null)
        {
            return field.IsStatic ? field.Name : "_builder." + field.Name;
        }

        var method = builder.GetMembers(targetName).OfType<IMethodSymbol>().FirstOrDefault();

        if (method is not null && method.Parameters.Length == 0)
        {
            // Generic factories need explicit type arguments — the names are taken verbatim, so they
            // must match the chain generics in scope at the call site (e.g. GetDefaultKey<TKey>()).
            var genericArgs = method.TypeParameters.Length > 0
                ? "<" + string.Join(", ", method.TypeParameters.Select(static tp => tp.Name)) + ">"
                : "";

            return (method.IsStatic ? targetName : "_builder." + targetName) + genericArgs + "()";
        }

        diagnostics.Add(Diagnostic.Create(
            PresetTargetNotFoundDescriptor,
            p.Locations.Length > 0 ? p.Locations[0] : null,
            targetName,
            builder.Name));

        return null;
    }

    internal static readonly DiagnosticDescriptor UndefinedStepWithDescriptor = new(
        "TFG0001",
        "StepWith does not match any StepFor order",
        "StepWith name '{0}' refers to order {1}, but no [StepFor] parameter or generic declares that order — every [StepWith] must match a [StepFor]",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor NoPrimaryConstructForDescriptor = new(
        "TFG0002",
        "Missing primary [ConstructFor] method",
        "Type '{0}' declares only [ConstructFor(inherit = true)] methods; exactly one plain [ConstructFor] method must define the stage chain",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor MultiplePrimaryConstructForDescriptor = new(
        "TFG0003",
        "Multiple primary [ConstructFor] methods",
        "Type '{1}' declares method '{0}' as a second primary [ConstructFor]; exactly one plain [ConstructFor] method is allowed — mark this one [ConstructFor(inherit = true)]",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor InheritedMarkupDescriptor = new(
        "TFG0004",
        "Stage markup on an inherited [ConstructFor] method",
        "Method '{0}' is [ConstructFor(inherit = true)] and inherits the primary stage chain; attribute '{1}' is not allowed here",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor MissingChainMemberDescriptor = new(
        "TFG0005",
        "Inherited [ConstructFor] method misses a chain member",
        "Method '{0}' is [ConstructFor(inherit = true)] and must declare the primary chain member '{1}' by name",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor ChainMemberMismatchDescriptor = new(
        "TFG0006",
        "Chain member type mismatch on an inherited method",
        "Method '{0}' is [ConstructFor(inherit = true)] and declares chain member '{1}' with a different type or constraint — it must match the primary by name and type",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor PresetTargetNotFoundDescriptor = new(
        "TFG0007",
        "Preset target not found",
        "The [Preset] target '{0}' is not a field or a parameterless method of the builder type '{1}'",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor PresetWithDefaultDescriptor = new(
        "TFG0008",
        "Preset combined with a default value",
        "Parameter '{0}' has both a [Preset] and an explicit default value — these are competing ways to omit the argument; keep only one",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor PresetTypeOnParameterDescriptor = new(
        "TFG0009",
        "Preset type target on a parameter",
        "A [Preset(typeof(...))] target cannot provide a value for a parameter — use a member name, or put the type target on a generic parameter",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}