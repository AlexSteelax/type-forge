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
    private const string InternalPrefix = "Internal";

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

        var isFactory = GetTypeForgeBuilderIsFactory(builder);

        // A factory builder carries no builder instance through the chain, so its terminal methods must
        // be static — an instance method would need the carried `_builder` that is not emitted.
        if (isFactory)
        {
            foreach (var instanceMethod in constructMethods.Where(static m => !m.IsStatic))
            {
                diagnostics.Add(Diagnostic.Create(
                    FactoryBuilderRequiresStaticConstructForDescriptor,
                    instanceMethod.Locations.Length > 0 ? instanceMethod.Locations[0] : null,
                    instanceMethod.Name,
                    builder.Name));
            }

            if (diagnostics.Count > 0)
            {
                return new TypeForgeResult(null, diagnostics.ToImmutableArray());
            }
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

        // Validate [StepWith]: every [StepWith(order)] must match a [StepFor(order)] — a parameter or a
        // generic declaring that exact order. An unmatched order is an error (TFG0001) and the name is
        // ignored. The trailing "undefined" stage sits one order above the max [StepFor] order.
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

        // Validate [StepWith] completeness: every [StepFor] order needs a [StepWith] name (TFG0012),
        // so stage transition method names never have to be derived from generic or argument names.
        foreach (var order in parameterByOrder.Keys.Concat(ordersDefinedByGenerics))
        {
            if (stepNames.ContainsKey(order))
            {
                continue;
            }

            diagnostics.Add(Diagnostic.Create(
                MissingStepWithDescriptor,
                primary.Locations.Length > 0 ? primary.Locations[0] : null,
                order));
        }

        // Recompute orders after dropping undefined names.
        stageOrders = parameterByOrder.Keys
            .Concat(stepNames.Keys)
            .Distinct()
            .OrderBy(static o => o)
            .ToArray();

        // The trailing "undefined" stage (parameters without [StepFor]) sits one order above the max
        // [StepFor] order; it is the terminal build stage.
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

        // The terminal build stage is the trailing "undefined" stage. When there are no
        // non-[StepFor] parameters, an argument-less terminal is still appended one order above the
        // last explicit stage, so the last [StepFor] stage remains a regular step (e.g.
        // ...Priority(3).Configure()).
        uint? effectiveTerminalOrder = nonStepForOrder
            ?? (stageOrders.Length > 0 ? maxStepForOrder!.Value + 1 : null);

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

            stages.Add(new StageModel(
                null,
                "Terminal",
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

                // A generic that is already introduced by mention in this stage's arguments does not
                // need its own [StepFor(order)] tag — marking it as well is a collision (TFG0015).
                foreach (var tp in primary.TypeParameters)
                {
                    if (GetGenericStepForOrder(tp) == order && mentioned.Contains(tp.Name))
                    {
                        diagnostics.Add(Diagnostic.Create(
                            GenericStepForWithArgumentsDescriptor,
                            tp.Locations.Length > 0 ? tp.Locations[0] : null,
                            tp.Name,
                            order));
                    }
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

                // A generic preset collides with a value preset on a parameter of the same stage: with
                // a defaulting argument present the preset belongs on the argument, so marking the
                // generic as well is double marking (TFG0014). A generic preset with only required
                // (non-preset) arguments stays legitimate — that is the sole place for the default.
                if (orderParameters.Any(static op => op.PresetValue is not null))
                {
                    foreach (var g in introduced.Where(static tp => tp.PresetType is not null))
                    {
                        diagnostics.Add(Diagnostic.Create(
                            GenericPresetWithArgumentsDescriptor,
                            g.Symbol.Locations.Length > 0 ? g.Symbol.Locations[0] : null,
                            g.Name));
                    }
                }

                // A value preset on a parameter closes the generics its type mentions from the preset
                // member's type: [Preset(nameof(NoVideo))] OptionSet<TVideo> video closes TVideo to
                // NoVideoOptions, so the generic itself does not need (and, per the rule above, must
                // not carry) its own [Preset].
                for (var i = 0; i < introduced.Count; i++)
                {
                    var g = introduced[i];
                    if (g.PresetType is not null)
                    {
                        continue;
                    }

                    foreach (var p in stageParameters)
                    {
                        var memberType = ResolvePresetMemberType(p, builder);
                        if (memberType is null)
                        {
                            continue;
                        }

                        var closed = MatchTypeArgument(p.Type, memberType, g.Name);
                        if (closed is not null)
                        {
                            introduced[i] = g with { PresetType = closed };
                            break;
                        }
                    }
                }

                stages.Add(new StageModel(
                    order,
                    stepNames.TryGetValue(order, out var stageName) ? stageName : "Stage" + order,
                    order == effectiveTerminalOrder,
                    introduced.ToImmutableArray(),
                    orderParameters));
            }

            // The trailing "undefined" stage: the non-[StepFor] parameters, the terminal build stage
            // (e.g. ...Accumulate(...).LeftOptions(left, options)). When there are no non-[StepFor]
            // parameters, it is an argument-less terminal appended after the last explicit stage.
            {
                var trailingOrder = nonStepForOrder ?? maxStepForOrder!.Value + 1;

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

                stages.Add(new StageModel(
                    trailingOrder,
                    "Terminal",
                    true,
                    introduced.ToImmutableArray(),
                    trailingParameters.ToImmutableArray()));
            }
        }

        ValidateInheritedMethods(inheritors, stages, primary, diagnostics);

        var buildMethods = constructMethods
            .Select(m => BuildBuildMethod(m, stages, builder, diagnostics))
            .Where(static m => m is not null)
            .Select(static m => m!)
            .ToImmutableArray();

        // The builder may be nested inside other types: the generated partial must re-declare the
        // whole containing chain (outermost first), so the emitted code nests the same way.
        var containingTypes = new List<ContainingTypeModel>();

        for (var current = builder.ContainingType; current is not null; current = current.ContainingType)
        {
            containingTypes.Add(new ContainingTypeModel(current));
        }

        containingTypes.Reverse();

        var model = new BuilderModel(
            builder.Name,
            builder.ContainingNamespace?.IsGlobalNamespace == true ? null : builder.ContainingNamespace?.ToDisplayString(),
            containingTypes.ToImmutableArray(),
            builder,
            builder.TypeParameters,
            ClassifyBuilderKind(builder),
            isFactory,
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

    /// <summary>Reads the <c>IsFactory</c> flag from <c>[TypeForgeBuilder]</c>: a static factory chain
    /// emits a static entry method and carries no builder instance through the stage structs.</summary>
    private static bool GetTypeForgeBuilderIsFactory(INamedTypeSymbol builder)
    {
        var attr = GetAttr(builder, "TypeForgeBuilderAttribute");

        if (attr is null)
        {
            return false;
        }

        foreach (var pair in attr.NamedArguments)
        {
            if (pair.Key == "IsFactory" && pair.Value.Value is bool b)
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

    private static BuildMethodModel? BuildBuildMethod(
        IMethodSymbol method,
        IReadOnlyList<StageModel> stages,
        INamedTypeSymbol builder,
        List<Diagnostic> diagnostics)
    {
        // "Internal" is a service prefix: it is always stripped from the public terminal name
        // (InternalBuild → Build). A method named exactly like the prefix would strip to an empty
        // public terminal name (TFG0011). A single terminal build stage is emitted directly on the
        // struct, where a public method named like the user's private [ConstructFor] method would
        // collide — so there the prefix is required (TFG0010) and without it no terminal is generated.
        var isSingleStepOnStruct = stages.Count == 1 && stages[0].IsBuild;

        if (method.Name == InternalPrefix)
        {
            diagnostics.Add(Diagnostic.Create(
                EmptyInternalNameDescriptor,
                method.Locations.Length > 0 ? method.Locations[0] : null,
                method.Name));

            return null;
        }

        string buildStageName;
        if (isSingleStepOnStruct)
        {
            if (!TryStripInternalPrefix(method.Name, out buildStageName))
            {
                diagnostics.Add(Diagnostic.Create(
                    SingleStepTerminalCollisionDescriptor,
                    method.Locations.Length > 0 ? method.Locations[0] : null,
                    method.Name));

                return null;
            }
        }
        else
        {
            buildStageName = TryStripInternalPrefix(method.Name, out var stripped) ? stripped : method.Name;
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

    /// <summary>Strips the <c>Internal</c> service prefix from a method name, yielding the public
    /// terminal name (<c>InternalBuild</c> → <c>Build</c>). Returns <c>false</c> when the name does not
    /// carry the prefix or the prefix leaves an empty name.</summary>
    private static bool TryStripInternalPrefix(string name, out string stripped)
    {
        if (name.StartsWith(InternalPrefix, StringComparison.Ordinal) && name.Length > InternalPrefix.Length)
        {
            stripped = name.Substring(InternalPrefix.Length);
            return true;
        }

        stripped = name;
        return false;
    }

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

    /// <summary>Resolves the type of the named member referenced by a parameter's <c>[Preset]</c>
    /// (field type or parameterless-method return type), without emitting any diagnostics.</summary>
    private static ITypeSymbol? ResolvePresetMemberType(IParameterSymbol p, INamedTypeSymbol builder)
    {
        var attr = GetAttr(p, PresetAttr);

        if (attr is null || attr.ConstructorArguments.Length == 0 || attr.ConstructorArguments[0].Value is not string targetName)
        {
            return null;
        }

        var field = builder.GetMembers(targetName).OfType<IFieldSymbol>().FirstOrDefault();
        if (field is not null)
        {
            return field.Type;
        }

        var method = builder.GetMembers(targetName).OfType<IMethodSymbol>().FirstOrDefault(m => m.Parameters.Length == 0);
        if (method is not null)
        {
            return method.ReturnType;
        }

        return null;
    }

    /// <summary>When a parameter type mentions a stage generic, returns the corresponding type argument
    /// of the preset member's type: <c>Box&lt;T&gt;</c> against a member of type <c>Box&lt;string&gt;</c>
    /// closes <c>T</c> to <c>string</c>. A match that yields another bare type parameter (e.g. a generic
    /// factory method's own parameter) is not a closure and returns <c>null</c>.</summary>
    private static ITypeSymbol? MatchTypeArgument(ITypeSymbol paramType, ITypeSymbol memberType, string genericName)
    {
        if (paramType is ITypeParameterSymbol paramTp)
        {
            return paramTp.Name == genericName && memberType is not ITypeParameterSymbol ? memberType : null;
        }

        if (paramType is INamedTypeSymbol namedParam && memberType is INamedTypeSymbol namedMember &&
            SymbolEqualityComparer.Default.Equals(namedParam.OriginalDefinition, namedMember.OriginalDefinition))
        {
            for (var i = 0; i < namedParam.TypeArguments.Length; i++)
            {
                var closed = MatchTypeArgument(namedParam.TypeArguments[i], namedMember.TypeArguments[i], genericName);
                if (closed is not null)
                {
                    return closed;
                }
            }

            return null;
        }

        if (paramType is IArrayTypeSymbol arrayParam && memberType is IArrayTypeSymbol arrayMember)
        {
            return MatchTypeArgument(arrayParam.ElementType, arrayMember.ElementType, genericName);
        }

        return null;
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

    internal static readonly DiagnosticDescriptor SingleStepTerminalCollisionDescriptor = new(
        "TFG0010",
        "Single-step [ConstructFor] method needs the 'Internal' prefix",
        "The [ConstructFor] method '{0}' declares no [StepFor] markup, so its single terminal build stage is emitted directly on the struct. Name the method with the service 'Internal' prefix (e.g. 'Internal{0}') so the generated public terminal can be named '{0}'. Without the prefix no public terminal is generated.",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor EmptyInternalNameDescriptor = new(
        "TFG0011",
        "The 'Internal' prefix must be followed by a name",
        "The [ConstructFor] method '{0}' is named exactly like the service 'Internal' prefix and would strip to an empty public terminal name. Append a name to it (e.g. 'InternalBuild').",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor MissingStepWithDescriptor = new(
        "TFG0012",
        "StepFor order needs a StepWith name",
        "Every [StepFor] order must have a matching [StepWith(order, name)]: stage transition method names are never derived from generic or argument names. Add a [StepWith] for order {0}.",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor FactoryBuilderRequiresStaticConstructForDescriptor = new(
        "TFG0013",
        "Factory builder requires static [ConstructFor] methods",
        "Type '{1}' is a factory builder ([TypeForgeBuilder(IsFactory = true)]): its [ConstructFor] method '{0}' must be static, because the factory chain carries no builder instance",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor GenericPresetWithArgumentsDescriptor = new(
        "TFG0014",
        "Generic preset collides with stage arguments",
        "Generic parameter '{0}' carries [Preset] while its stage also declares arguments — with arguments present the preset belongs on the argument ([Preset(...)] on the parameter), not on the generic; double marking is a collision",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor GenericStepForWithArgumentsDescriptor = new(
        "TFG0015",
        "Generic [StepFor] collides with stage arguments",
        "Generic parameter '{0}' is marked [StepFor({1})] but is already introduced by mention in this stage's arguments — the attribute belongs on the argument, not on the generic; double marking is a collision",
        "Steelax.TypeForge.Generator",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}