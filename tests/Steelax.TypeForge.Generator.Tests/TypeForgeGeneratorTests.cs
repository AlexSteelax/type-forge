using static Steelax.TypeForge.Generator.Tests.TestMarshal;

namespace Steelax.TypeForge.Generator.Tests;

public class TypeForgeGeneratorTests
{
    private static readonly string CommonSource = GetNoCompilationSource("Common");

    [Fact]
    public void GeneratesExplicitStages()
    {
        var run = RunGenerator(CommonSource, GetNoCompilationSource("WarmingDefinition"));
        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => $"{t.FilePath}\n{t.GetText(TestContext.Current.CancellationToken).ToString()}"));

        Assert.True(all.Contains("StageArgs<TValue, TKey> PartitionBy<TValue, TKey>("), all);
        Assert.True(all.Contains("Stage1Args<TValue, TKey, THasher> WithHasher<THasher>("), all);
        Assert.True(all.Contains("Build<TKey, TValue, TGroup, TWarm, THasher>"), all);
        Assert.True(all.Contains("Build(global::Steelax.TypeForge.Generator.Tests.Common.Context<TValue> left"), all);
    }

    [Fact]
    public void UnmatchedStepWith_ReportsErrorAndIsIgnored()
    {
        var run = RunGenerator(CommonSource, GetNoCompilationSource("GhostStepDefinition"));

        var diagnostics = run.Diagnostics
            .Where(static d => d.Id == "TFG0001")
            .ToArray();

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));
        Assert.True(diagnostics.Length == 1, $"expected 1 TFG0001, got {diagnostics.Length}: {string.Join(";", run.Diagnostics.Select(d => d.ToString()))}");
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);

        Assert.False(all.Contains("Ghost("), all);
        Assert.True(all.Contains("Build(global::Steelax.TypeForge.Generator.Tests.Common.Context<TValue> left"), all);
    }

    [Fact]
    public void EmptyTerminalStage_IsLegitimateEndPattern()
    {
        var run = RunGenerator(CommonSource, GetNoCompilationSource("EndChainDefinition"));
        Assert.False(run.Diagnostics.Any(d => d.Id == "TFG0001"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));
        Assert.True(all.Contains("End(global::Steelax.TypeForge.Generator.Tests.Common.Context<TValue> left"), all);
    }

    [Fact]
    public void InheritedConstructFor_ReusesPrimaryChain()
    {
        // The second method carries no stage markup, so it is automatically an alternative terminal
        // reusing the primary chain — it must be accepted and emit a second terminal without any of
        // the new diagnostics firing.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("WarmingDefinition"));

        Assert.False(run.Diagnostics.Any(d => d.Id is "TFG0002" or "TFG0003" or "TFG0004" or "TFG0005"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));
        Assert.True(all.Contains("Build<TKey, TValue, TGroup, TWarm, THasher>"), all);
        Assert.True(all.Contains("BuildWarm<TKey, TValue, TGroup, TWarm, THasher>"), all);
    }

    [Fact]
    public void FactoryBuilderWithInstanceConstructFor_ReportsError()
    {
        // [TypeForgeBuilder(IsFactory = true)] generates a static entry and carries no builder
        // instance; an instance [ConstructFor] would need the `_builder` field that is not emitted.
        var run = RunGenerator(GetNoCompilationSource("FactoryInstanceDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0013").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void GenericPresetWithStageArguments_ReportsError()
    {
        // With arguments present the preset belongs on the argument; marking the generic as well is
        // a collision.
        var run = RunGenerator(GetNoCompilationSource("PresetCollisionDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0014").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void GenericStepForWithStageArguments_ReportsError()
    {
        // A generic introduced by mention in a stage argument must not carry its own [StepFor] tag.
        var run = RunGenerator(GetNoCompilationSource("StepForCollisionDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0015").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void StageConstructor_OmitsParameterDefaults()
    {
        // Defaults are copied onto the generated public entry and terminal methods so callers can omit
        // arguments, but the internal stage struct constructor is called by generated code with explicit
        // arguments — copying the default there would be meaningless noise.
        var run = RunGenerator(GetNoCompilationSource("DefaultStageCtorDefinition"));
        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        // The public entry keeps the defaults so callers can omit arguments; the internal stage
        // struct constructor drops them (it is called by generated code with explicit arguments).
        Assert.Contains("PickName(string breed = \"Mixed\", int temperament = 5)", all);
        Assert.Contains(", string breed, int temperament)", all);
        Assert.DoesNotContain(", string breed = ", all);
    }

    [Fact]
    public void ConstructForMethodsWithoutMarkup_AreStandaloneTerminals()
    {
        // No [StepWith]/[StepFor] anywhere: every [ConstructFor] method is its own single-step
        // terminal emitted directly on the struct, no primary required.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("StandaloneTerminalsDefinition"));

        Assert.False(run.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));
        Assert.Contains(" Build<TValue, TKey>(", all);
        Assert.Contains(" BuildWarm<TValue, TKey, TWarm>(", all);
    }

    [Fact]
    public void MultiplePrimaries_ReportError()
    {
        var run = RunGenerator(CommonSource, GetNoCompilationSource("MultiplePrimariesDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0003").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void SecondChainDefiningMethod_WithStageMarkup_ReportsError()
    {
        // Stage markup on a second [ConstructFor] method makes it a second chain-defining method —
        // the generator must emit TFG0003 (error).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("InheritedMarkupDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0003").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void SecondChainDefiningMethod_WithStepWithOnly_ReportsError()
    {
        // Even a bare [StepWith] on a second [ConstructFor] method marks it as chain-defining
        // (TFG0003), so stage names cannot be re-declared.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("InvalidTerminalNameOverrideDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0003").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void AlternativeTerminal_PresetOnPrimaryGeneric_ReportsError()
    {
        // An alternative terminal may [Preset] its own generics, but not one the primary declares —
        // that generic's preset is owned by the chain (TFG0004).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("InheritedPresetOnPrimaryGenericDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0004").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void InheritedConstructFor_MissingChainMember_ReportsError()
    {
        var run = RunGenerator(CommonSource, GetNoCompilationSource("MissingChainMemberDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0005").ToArray();
        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static d => Assert.Equal(DiagnosticSeverity.Error, d.Severity));
    }

    [Fact]
    public void InheritedConstructFor_WithTypePresetOnNewGeneric_EmitsBothTerminalFlavours()
    {
        // The edge case: an inheritor introduces its own terminal generic with [Preset]. The
        // generated terminal stage must expose both the free-generic flavour (generic supplied
        // explicitly) and the pre-applied preset flavour, without TFG0004 firing for the new generic.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("InheritedPresetTerminalDefinition"));

        Assert.False(run.Diagnostics.Any(d => d.Id is "TFG0004" or "TFG0005"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        // Free flavour: the terminal generic is declared explicitly and its constraint is carried.
        Assert.Contains("Build<TWarm>(", all);
        Assert.Contains("Build<TValue, TKey, TWarm>", all);
        Assert.Contains("where TWarm : struct", all);

        // Preset flavour: the terminal generic is closed by the constraint interface.
        Assert.Contains("Build(global::Steelax.TypeForge.Generator.Tests.Common.Context<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options, global::Steelax.TypeForge.Generator.Tests.Common.IFactory<TKey, TValue, global::Steelax.TypeForge.Generator.Tests.Common.RestrictedStruct<TKey>>", all);
        Assert.Contains("Build<TValue, TKey, global::Steelax.TypeForge.Generator.Tests.Common.RestrictedStruct<TKey>>", all);
    }

    [Fact]
    public void InheritedConstructFor_WithEmptyTerminalStepWith_LandsNewMembersOnLastStage()
    {
        // The primary's terminal build stage is the empty "End" pattern; the inheritor's own new
        // argument and generic (with [Preset]) land on the same last stage.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("EndPresetMultiDefinition"));

        Assert.False(run.Diagnostics.Any(d => d.Id is "TFG0001" or "TFG0004" or "TFG0005"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        // Primary: the terminal is the End() pattern — its own arguments are the non-StepFor ones.
        Assert.Contains("End<TValue>(global::Steelax.TypeForge.Generator.Tests.Common.Context<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options)", all);
        Assert.Contains("End<TValue, TKey, THasher>", all);

        // Inheritor: the new argument and generic land on the same stage.
        Assert.Contains("End<TValue, TWarm>(global::Steelax.TypeForge.Generator.Tests.Common.Context<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options, global::Steelax.TypeForge.Generator.Tests.Common.IFactory<TKey, TValue, TWarm>", all);
        Assert.Contains("where TWarm : struct", all);
        Assert.Contains("End<TValue, TKey, THasher, TWarm>", all);

        // Inheritor preset flavour: TWarm is closed by its constraint interface.
        Assert.Contains("End<TValue>(global::Steelax.TypeForge.Generator.Tests.Common.Context<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options, global::Steelax.TypeForge.Generator.Tests.Common.IFactory<TKey, TValue, global::Steelax.TypeForge.Generator.Tests.Common.SecondRestrictedStruct<TKey>>", all);
        Assert.Contains("End<TValue, TKey, THasher, global::Steelax.TypeForge.Generator.Tests.Common.SecondRestrictedStruct<TKey>>", all);
    }

    [Fact]
    public void ConstructForMethodName_DoesNotAffectRecognition()
    {
        // Terminal methods are located by the [ConstructFor] attribute alone: the emitted invocations
        // must use the actual method names (Create / Execute), not a hard-coded "Build".
        var run = RunGenerator(CommonSource, GetNoCompilationSource("NamedMethodDefinition"));

        Assert.False(run.Diagnostics.Any(d => d.Id is "TFG0002" or "TFG0003" or "TFG0004" or "TFG0005"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        Assert.Contains("NamedMethodBuilder.Create<TValue, TKey>(", all);
        Assert.Contains("NamedMethodBuilder.Execute<TValue, TKey, TWarm>(", all);
        Assert.DoesNotContain(".Build<", all);
    }

    [Fact]
    public void InheritedConstructFor_TerminalNamedAfterMethod()
    {
        // The terminal method is named after the [ConstructFor] method itself.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("TerminalNameOverrideDefinition"));

        Assert.False(run.Diagnostics.Any(d => d.Id is "TFG0002" or "TFG0003" or "TFG0004" or "TFG0005"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        Assert.Contains("WarmAccumulate<TWarm>(global::Steelax.TypeForge.Generator.Tests.Common.Context<TValue> left", all);
        Assert.Contains("Build(global::Steelax.TypeForge.Generator.Tests.Common.Context<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options)", all);
    }

    [Fact]
    public void InheritedConstructFor_ChainMemberTypeMismatch_ReportsError()
    {
        // Every [StepFor]-marked chain member must be declared exactly by name and type: a mismatched
        // parameter type or generic constraint is TFG0006 (error).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("ChainMemberMismatchDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0006").ToArray();
        Assert.Equal(2, diagnostics.Length);
        Assert.All(diagnostics, static d => Assert.Equal(DiagnosticSeverity.Error, d.Severity));
    }

    [Fact]
    public void ValuePresetWithDefaultValue_ReportsError()
    {
        // [Preset] and an explicit default value are competing ways to omit the argument (TFG0008).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("ValuePresetWithDefaultDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0008").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void PresetTargetNotFound_ReportsError()
    {
        // A [Preset] member target that resolves to no field and no parameterless method (TFG0007).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("PresetTargetNotFoundDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0007").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void PresetTypeTargetOnParameter_ReportsError()
    {
        // A typeof(...) target cannot provide a value for a parameter — it only closes a generic
        // parameter (TFG0009).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("PresetTypeOnParameterDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0009").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void SingleStepBuilder_WithoutInternalPrefix_ReportsError()
    {
        // A single-step [ConstructFor] method must use the "Internal" service prefix, otherwise the
        // generated public terminal would collide with it (TFG0010).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("SingleStepCollisionDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0010").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void InternalPrefixOnly_ReportsError()
    {
        // A method named exactly "Internal" would strip to an empty public terminal name (TFG0011).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("EmptyInternalNameDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0011").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void StepForWithoutStepWith_ReportsError()
    {
        // Stage transition method names are never derived from argument or generic names, so every
        // [StepFor] order needs a [StepWith] name (TFG0012).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("MissingStepWithDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0012").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void CustomTypeDefaults_AreEmittedFullyQualified()    {
        // Defaults of custom types (enum member, default(SomeStruct)) referenced by simple name in the
        // source would not resolve in the generated file (no usings, parent namespace) — the generator
        // must emit them with global:: qualification.
        var run = RunGenerator(GetNoCompilationSource("EnumDefaultDefinition"));

        Assert.False(run.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));
        Assert.Contains("global::Steelax.TypeForge.Generator.Tests.Defaults.Flavor.Vanilla", all);
        Assert.Contains("default(global::Steelax.TypeForge.Generator.Tests.Defaults.Size)", all);
        Assert.DoesNotContain("= Flavor.Vanilla", all);
        Assert.DoesNotContain("default(Size)", all);
    }

    [Fact]
    public void NestedBuilder_EmitsContainingChainAndHintNames()
    {
        var run = RunGenerator(CommonSource, GetNoCompilationSource("NestedBuilderDefinition"));

        Assert.False(run.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        // Hint names carry the namespace + containing path, with a -N arity suffix on every generic
        // type in the path (containing types included), so same-named hosts of different arity do not
        // collide.
        var paths = string.Join("\n", run.GeneratedTrees.Select(static t => t.FilePath));
        Assert.Contains("TypeForge.Steelax.TypeForge.Generator.Tests.SpoolerContainer.AsyncSpooler-2.g.cs", paths);
        Assert.Contains("TypeForge.Steelax.TypeForge.Generator.Tests.GenericHost-1.SimpleBuilder.g.cs", paths);
        Assert.Contains("TypeForge.Steelax.TypeForge.Generator.Tests.CollisionHost-1.ReusedBuilder.g.cs", paths);
        Assert.Contains("TypeForge.Steelax.TypeForge.Generator.Tests.CollisionHost-2.ReusedBuilder.g.cs", paths);

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));
        var normalized = all.Replace("\r\n", "\n");

        // The containing types are re-declared as partial with their modifiers and generic arity.
        Assert.Contains("public static partial class SpoolerContainer", all);
        Assert.Contains("public partial struct AsyncSpooler<TValue, TKey>", all);
        Assert.Contains("public partial class GenericHost<TContext>", all);
        Assert.Contains("where TContext : class", all);
        Assert.Contains("public partial struct SimpleBuilder", all);

        // Nesting is reflected by indentation: namespace body, each containing type and the builder
        // add a level (4 spaces per level).
        Assert.Contains("\n    public static partial class SpoolerContainer\n    {\n        public partial struct AsyncSpooler<TValue, TKey>\n        {", normalized);
        Assert.Contains("\n    public partial class GenericHost<TContext>\n    where TContext : class\n    {\n        public partial struct SimpleBuilder\n        {", normalized);
        Assert.Contains("\n            public StageArgs PartitionBy(global::Steelax.TypeForge.Generator.Tests.Common.MapSelector<TValue, TKey> selector)\n            {", normalized);

        // The carried builder field resolves through the containing path.
        Assert.Contains("global::Steelax.TypeForge.Generator.Tests.SpoolerContainer.AsyncSpooler<TValue, TKey> _builder;", all);
    }

    [Fact]
    public void ConstraintReferencingLaterGeneric_IsHoistedIntoEntryStage()
    {
        // TKey is referenced only by TKeySelector's constraint, not by any stage parameter type: the
        // generator must hoist TKey into the entry stage so the where clause is emitted where TKey is
        // an in-scope type parameter (otherwise the generated code would not compile).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("ConstraintForwardingDefinition"));

        Assert.False(run.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        Assert.Contains("PartitionBy<TKeySelector, TKey>(TKeySelector keySelector)", all);
        Assert.Contains("StageArgs<TKeySelector, TKey>", all);
        Assert.Contains("where TKeySelector : struct, global::Steelax.TypeForge.Generator.Tests.Common.IRestrictedStruct<TKey>", all);
        Assert.Contains("Accumulate<THasher, TGroup, TWarm>", all);
    }

    [Fact]
    public void ConstraintModifiers_AreTransferredVerbatim()
    {
        // The special constraint modifiers (struct, class, class?, notnull, unmanaged, new(), allows
        // ref struct) and the type constraints (nullable base, interface, type-parameter reference)
        // must be reproduced exactly on the generated where clauses.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("ConstraintTransferDefinition"));

        Assert.False(run.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        Assert.Contains("where TStruct : struct", all);
        Assert.Contains("where TClass : class", all);
        Assert.Contains("where TClassQ : class?", all);
        Assert.Contains("where TNotnull : notnull", all);
        Assert.Contains("where TUnmanaged : unmanaged", all);
        Assert.Contains("where TNew : new()", all);
        Assert.Contains("where TAllows : allows ref struct", all);
        Assert.Contains("where TBase : global::Steelax.TypeForge.Generator.Tests.ConstraintBase?", all);
        Assert.Contains("where TMapper : global::Steelax.TypeForge.Generator.Tests.Common.IRestrictedStruct<TStruct>", all);

        // unmanaged must not degrade to struct.
        Assert.DoesNotContain("where TUnmanaged : struct", all);
    }

    [Fact]
    public void BuilderTypeParameterPreset_ClosesGenericToBuilderType()
    {
        // [Preset(nameof(T))] T2 pins the chain generic to the builder's own type parameter T, on both
        // the single-step terminal and a [StepFor] branch: each emits a free-generic flavour and a
        // preset flavour substituting T.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("BuilderPresetDefinition"));

        Assert.False(run.Diagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        // Single-step terminal: Call() presets T2 := T, Call<T2>() stays free.
        Assert.Contains("public void Call()", all);
        Assert.Contains("public void Call<T2>()", all);
        Assert.Contains("InternalCall<T>()", all);
        Assert.Contains("InternalCall<T2>()", all);

        // StepFor branch: SetValue() presets TValue := T (returning StageArgs<T>), SetValue<TValue>()
        // stays free; the terminal is generic over the carried TValue, bound to T in the preset chain.
        Assert.Contains("public StageArgs<T> SetValue(string key)", all);
        Assert.Contains("public StageArgs<TValue> SetValue<TValue>(string key)", all);
        Assert.Contains("InternalBuild<TValue>(_key)", all);
    }
}
