using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Steelax.TypeForge.Generator;

/// <summary>Builds the <see cref="BuilderModel"/> from a <c>[TypeForgeBuilder]</c> struct and its
/// <c>[ConstructFor]</c> build methods.</summary>
internal static class TypeForgeAnalyzer
{
    private const string ConstructForAttr = "ConstructForAttribute";
    private const string StepForAttr = "StepForAttribute";
    private const string StepWithAttr = "StepWithAttribute";
    private const string TypePresetAttr = "TypePresetAttribute";
    private const string SealWithAttr = "SealWithAttribute";
    private const string DoneWithAttr = "DoneWithAttribute";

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
        var primarySealName = GetStringArgument(GetAttr(primary, SealWithAttr));
        var primaryDoneName = GetStringArgument(GetAttr(primary, DoneWithAttr));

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
        // stage, which is named via [DoneWith]) is an error (TFG0001) and the name is ignored. The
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
        // [StepFor] order; by default it is the terminal build stage (named by [DoneWith] or derived
        // "LeftOptions").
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

        uint? baseTerminalOrder = nonStepForOrder ?? buildOrder;

        // The first [SealWith] (the primary's, else the first inheritor's in declaration order) seals
        // the chain: an empty terminal stage is added above the trailing stage, which then becomes a
        // regular step, e.g. PartitionBy(...).Accumulate(...).LeftOptions(...).AsDog().
        uint? sealedTerminalOrder = null;
        string? sealName = null;

        var firstInheritorSealName = inheritors
            .Select(m => GetStringArgument(GetAttr(m, SealWithAttr)))
            .FirstOrDefault(static n => n is not null);

        if (baseTerminalOrder is uint terminalBase && (primarySealName ?? firstInheritorSealName) is string firstSeal)
        {
            sealedTerminalOrder = terminalBase + 1;
            sealName = firstSeal;
        }

        var effectiveTerminalOrder = sealedTerminalOrder ?? baseTerminalOrder;

        var known = new HashSet<string>(builder.TypeParameters.Select(static tp => tp.Name), StringComparer.Ordinal);

        // Parameters captured by the explicit (non-trailing) stages; the remaining parameters belong
        // to the trailing "undefined" stage.
        var explicitChainFieldNames = new HashSet<string>(StringComparer.Ordinal);
        var explicitChainGenericNames = new HashSet<string>(StringComparer.Ordinal);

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
                    introduced.Add(BuildTypeParam(tp));
                }
            }

            var singleStageName = primarySealName ?? primaryDoneName ??
                DeriveStageName(null, primary.Parameters.Select(static p => p.Name).ToArray(), introduced.ToImmutableArray(), stepNames);

            stages.Add(new StageModel(
                null,
                singleStageName,
                true,
                introduced.ToImmutableArray(),
                primary.Parameters.Select(static p => new ParameterModel(p.Name, p.Type)).ToImmutableArray()));
        }
        else
        {
            // Process explicit stages in ascending order. They never carry the non-[StepFor] params,
            // which belong to the trailing "undefined" stage (or the sealed terminal above it). An
            // order without [StepFor] members that equals the trailing order is just the trailing
            // stage's name and is consumed by it.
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
                    introduced.Add(BuildTypeParam(tp));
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
                        introduced.Add(BuildTypeParam(tp));
                    }
                }

                var orderParameters = stageParameters
                    .Select(static p => new ParameterModel(p.Name, p.Type))
                    .ToImmutableArray();

                foreach (var p in orderParameters)
                {
                    explicitChainFieldNames.Add(p.Name);
                }

                foreach (var tp in introduced)
                {
                    explicitChainGenericNames.Add(tp.Name);
                }

                stages.Add(new StageModel(
                    order,
                    DeriveStageName(order, orderParameters.Select(static p => p.Name).ToArray(), introduced.ToImmutableArray(), stepNames),
                    order == effectiveTerminalOrder,
                    introduced.ToImmutableArray(),
                    orderParameters));
            }

            // The trailing "undefined" stage: the non-[StepFor] parameters, by default the terminal
            // (e.g. ...Accumulate(...).LeftOptions(left, options)). When the chain is sealed, it is a
            // regular step that also captures each inheritor's own trailing arguments, so the sealed
            // terminal above it stays strictly empty.
            if (nonStepForOrder is uint trailingOrder)
            {
                var trailingParameters = new List<ParameterModel>();
                var trailingSymbols = new List<IParameterSymbol>();

                void AddTrailing(IParameterSymbol p)
                {
                    if (trailingParameters.Any(tp => tp.Name == p.Name))
                    {
                        return;
                    }

                    trailingParameters.Add(new ParameterModel(p.Name, p.Type));
                    trailingSymbols.Add(p);
                }

                foreach (var p in nonStepForParameters)
                {
                    AddTrailing(p);
                }

                if (sealedTerminalOrder is not null)
                {
                    foreach (var method in inheritors)
                    {
                        foreach (var p in method.Parameters.Where(p => GetStepForOrder(p) is null && !explicitChainFieldNames.Contains(p.Name)))
                        {
                            AddTrailing(p);
                        }
                    }
                }

                var introduced = new List<TypeParamModel>();
                var mentionedSymbols = new List<ITypeParameterSymbol>();
                foreach (var p in trailingSymbols)
                {
                    CollectTypeParameterSymbols(p.Type, mentionedSymbols);
                }

                foreach (var tp in mentionedSymbols)
                {
                    if (known.Contains(tp.Name))
                    {
                        continue;
                    }

                    known.Add(tp.Name);
                    introduced.Add(BuildTypeParam(tp));
                }

                var trailingName = primaryDoneName ??
                    DeriveStageName(trailingOrder, nonStepForParameters.Select(static p => p.Name).ToArray(), introduced.ToImmutableArray(), stepNames);

                stages.Add(new StageModel(
                    trailingOrder,
                    trailingName,
                    effectiveTerminalOrder == trailingOrder,
                    introduced.ToImmutableArray(),
                    trailingParameters.ToImmutableArray()));
            }

            // The sealed terminal: the first [SealWith] adds an empty terminal stage above the
            // trailing stage, e.g. ...LeftOptions(...).AsDog().
            if (sealedTerminalOrder is uint sealedOrder)
            {
                stages.Add(new StageModel(
                    sealedOrder,
                    sealName!,
                    true,
                    ImmutableArray<TypeParamModel>.Empty,
                    ImmutableArray<ParameterModel>.Empty));
            }
        }

        // The shared chain members that every terminal path must declare: the explicit stages' fields
        // and generics plus the primary's trailing "undefined" stage contribution. An inheritor's own
        // trailing arguments (e.g. warmFactory) are per-path, not shared chain members.
        var sharedChainFieldNames = new HashSet<string>(explicitChainFieldNames);
        foreach (var p in nonStepForParameters)
        {
            sharedChainFieldNames.Add(p.Name);
        }

        var sharedChainGenericNames = new HashSet<string>(explicitChainGenericNames);
        foreach (var p in nonStepForParameters)
        {
            var mentioned = new List<string>();
            CollectTypeParameterNames(p.Type, mentioned);
            foreach (var name in mentioned)
            {
                sharedChainGenericNames.Add(name);
            }
        }

        var buildStageIndex = stages.Count - 1;

        ValidateInheritedMethods(inheritors, stages, sealedTerminalOrder, primarySealName is not null, sharedChainFieldNames, sharedChainGenericNames, primary, diagnostics);

        var buildMethods = constructMethods
            .Select(m => BuildBuildMethod(m, buildStageIndex, stages, sealedTerminalOrder, explicitChainFieldNames))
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
    /// <c>[StepFor]</c> are forbidden, <c>[SealWith]</c> is always allowed (it names the method's own
    /// terminal), and <c>[DoneWith]</c> is allowed only when the primary declares no <c>[SealWith]</c>.
    /// A <c>[TypePreset]</c> on a generic declared by the primary is forbidden. The method must also
    /// declare every chain member (stage parameter and stage generic) of the primary by name.</summary>
    private static void ValidateInheritedMethods(
        IEnumerable<IMethodSymbol> inheritors,
        IEnumerable<StageModel> stages,
        uint? sealedTerminalOrder,
        bool primaryHasSealWith,
        HashSet<string> sharedChainFieldNames,
        HashSet<string> sharedChainGenericNames,
        IMethodSymbol primary,
        List<Diagnostic> diagnostics)
    {
        var inheritorList = inheritors.ToArray();

        if (inheritorList.Length == 0)
        {
            return;
        }

        var chainFieldNames = sharedChainFieldNames;
        var chainGenericNames = sharedChainGenericNames;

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

            if (primaryHasSealWith && GetAttr(method, DoneWithAttr) is not null)
            {
                diagnostics.Add(Diagnostic.Create(
                    InheritedMarkupDescriptor,
                    method.Locations.Length > 0 ? method.Locations[0] : null,
                    method.Name,
                    "[DoneWith]"));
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

                if (GetAttr(typeParameter, TypePresetAttr) is not null && primaryTypeParamNames.Contains(typeParameter.Name))
                {
                    diagnostics.Add(Diagnostic.Create(
                        InheritedMarkupDescriptor,
                        typeParameter.Locations.Length > 0 ? typeParameter.Locations[0] : null,
                        method.Name,
                        "[TypePreset]"));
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
        }

        // Inheritors sharing a sealed terminal are polymorphic: the sealed terminal is strictly empty,
        // so their contributions to the shared trailing "undefined" stage must coincide (the choice
        // between them is the terminal name only).
        if (sealedTerminalOrder is not null && inheritorList.Length > 1)
        {
            var reference = TerminalShape(inheritorList[0], chainFieldNames, chainGenericNames);

            foreach (var method in inheritorList.Skip(1))
            {
                if (TerminalShape(method, chainFieldNames, chainGenericNames) == reference)
                {
                    continue;
                }

                diagnostics.Add(Diagnostic.Create(
                    TerminalShapeMismatchDescriptor,
                    method.Locations.Length > 0 ? method.Locations[0] : null,
                    method.Name));
            }
        }
    }

    /// <summary>A canonical "shape" of a method's contribution to the trailing "undefined" stage: its
    /// arguments and new generics (the ones not captured by the shared chain), with the method's own
    /// new generics mapped to <c>T0..Tn</c> so that only the shape is compared.</summary>
    private static string TerminalShape(IMethodSymbol method, HashSet<string> chainFieldNames, HashSet<string> chainGenericNames)
    {
        var newGenerics = method.TypeParameters
            .Where(tp => !chainGenericNames.Contains(tp.Name))
            .ToArray();

        var substitutions = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < newGenerics.Length; i++)
        {
            substitutions[newGenerics[i].Name] = "T" + i;
        }

        var argShapes = method.Parameters
            .Where(p => !chainFieldNames.Contains(p.Name))
            .Select(p => TypeRenderer.Render(p.Type, substitutions))
            .ToArray();

        var genericShapes = newGenerics
            .Select(tp => RenderTypeParameterShape(tp, substitutions))
            .ToArray();

        return string.Join(",", argShapes) + ";" + string.Join(",", genericShapes);
    }

    private static string RenderTypeParameterShape(ITypeParameterSymbol tp, IReadOnlyDictionary<string, string> substitutions)
    {
        var constraints = new List<string>();

        if (tp.HasReferenceTypeConstraint) constraints.Add("class");
        if (tp.HasValueTypeConstraint) constraints.Add("struct");
        if (tp.HasUnmanagedTypeConstraint) constraints.Add("unmanaged");
        if (tp.HasNotNullConstraint) constraints.Add("notnull");
        if (tp.HasConstructorConstraint) constraints.Add("new()");

        foreach (var constraint in tp.ConstraintTypes)
        {
            constraints.Add(TypeRenderer.Render(constraint, substitutions));
        }

        return substitutions[tp.Name] + ":" + string.Join(",", constraints);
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
        int buildStageIndex,
        IReadOnlyList<StageModel> stages,
        uint? sealedTerminalOrder,
        HashSet<string> explicitChainFieldNames)
    {
        var buildStage = stages[buildStageIndex];
        var buildStageName = buildStage.Name;

        // The terminal method name: [SealWith] always overrides it for this method; [DoneWith] names
        // its own terminal when the chain is not sealed (the terminal is the trailing "undefined"
        // stage). Otherwise the shared terminal stage name applies.
        if (GetStringArgument(GetAttr(method, SealWithAttr)) is string sealName)
        {
            buildStageName = sealName;
        }
        else if (sealedTerminalOrder is null && GetStringArgument(GetAttr(method, DoneWithAttr)) is string doneName)
        {
            buildStageName = doneName;
        }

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
            .Select(BuildTypeParam)
            .ToImmutableArray();

        var invocationTypeArguments = method.TypeParameters
            .Select(static tp => tp.Name)
            .ToImmutableArray();

        var buildParameters = method.Parameters
            .Where(p => !fieldNames.Contains(p.Name))
            .Select(static p => new ParameterModel(p.Name, p.Type))
            .ToImmutableArray();

        var invocationArguments = method.Parameters
            .Select(p => fieldNames.Contains(p.Name) ? "_" + p.Name : p.Name)
            .ToImmutableArray();

        // The method's own contribution to the trailing "undefined" stage: its parameters that are not
        // captured by the explicit stages (used when the chain is sealed and the trailing stage is a
        // regular step with per-path overloads).
        var trailingArguments = method.Parameters
            .Where(p => !explicitChainFieldNames.Contains(p.Name))
            .Select(static p => new ParameterModel(p.Name, p.Type))
            .ToImmutableArray();

        return new BuildMethodModel(
            buildStageName,
            method.Name,
            method.IsStatic,
            method.ReturnType,
            newTypeParameters,
            buildParameters,
            invocationTypeArguments,
            invocationArguments,
            trailingArguments);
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

    private static TypeParamModel BuildTypeParam(ITypeParameterSymbol tp)
    {
        var presetAttr = GetAttr(tp, TypePresetAttr);
        ITypeSymbol? preset = null;

        if (presetAttr is not null && presetAttr.ConstructorArguments.Length > 0 &&
            presetAttr.ConstructorArguments[0].Value is ITypeSymbol presetSymbol)
        {
            preset = presetSymbol;
        }

        return new TypeParamModel(tp.Name, tp, preset);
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

    private static void CollectTypeParameterSymbols(ITypeSymbol type, List<ITypeParameterSymbol> into)
    {
        switch (type)
        {
            case ITypeParameterSymbol tp:
                if (into.All(t => !SymbolEqualityComparer.Default.Equals(t, tp)))
                {
                    into.Add(tp);
                }

                break;

            case IArrayTypeSymbol array:
                CollectTypeParameterSymbols(array.ElementType, into);
                break;

            case INamedTypeSymbol named:
                foreach (var arg in named.TypeArguments)
                {
                    CollectTypeParameterSymbols(arg, into);
                }

                break;

            default:
                break;
        }
    }

    private static AttributeData? GetAttr(ISymbol symbol, string name) =>
        symbol.GetAttributes().FirstOrDefault(a => a.AttributeClass?.Name == name);

    private static string? GetStringArgument(AttributeData? attr)
    {
        if (attr is null || attr.ConstructorArguments.Length == 0 || attr.ConstructorArguments[0].Value is not string s)
        {
            return null;
        }

        return string.IsNullOrWhiteSpace(s) ? null : s;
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

    internal static readonly DiagnosticDescriptor TerminalShapeMismatchDescriptor = new(
        "TFG0006",
        "Mismatched trailing-stage arguments on a sealed terminal",
        "Method '{0}' is [ConstructFor(inherit = true)] and shares a sealed terminal stage, but its trailing-stage arguments and generics differ from the other inheritors — they must coincide",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}