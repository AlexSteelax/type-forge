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
        Assert.True(all.Contains("LeftOptions("), all);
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
        Assert.True(all.Contains("LeftOptions(global::Steelax.TypeForge.Generator.Tests.Common.Fuse<TValue> left"), all);
    }

    [Fact]
    public void EmptyTerminalStage_IsLegitimateEndPattern()
    {
        var run = RunGenerator(CommonSource, GetNoCompilationSource("EndChainDefinition"));
        Assert.False(run.Diagnostics.Any(d => d.Id == "TFG0001"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));
        Assert.True(all.Contains("End(global::Steelax.TypeForge.Generator.Tests.Common.Fuse<TValue> left"), all);
    }

    [Fact]
    public void InheritedConstructFor_ReusesPrimaryChain()
    {
        // The second method is [ConstructFor(inherit = true)]: it must be accepted and emit a second
        // terminal without any of the new diagnostics firing.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("WarmingDefinition"));

        Assert.False(run.Diagnostics.Any(d => d.Id is "TFG0002" or "TFG0003" or "TFG0004" or "TFG0005"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));
        Assert.True(all.Contains("Build<TKey, TValue, TGroup, TWarm, THasher>"), all);
        Assert.True(all.Contains("Build<TKey, TValue, TGroup, TWarm, THasher>"), all);
    }

    [Fact]
    public void OnlyInheritedConstructFor_ReportsMissingPrimary()
    {
        var run = RunGenerator(CommonSource, GetNoCompilationSource("NoPrimaryDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0002").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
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
    public void InheritedConstructFor_WithStageMarkup_ReportsError()
    {
        var run = RunGenerator(CommonSource, GetNoCompilationSource("InheritedMarkupDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0004").ToArray();
        Assert.NotEmpty(diagnostics);
        Assert.All(diagnostics, static d => Assert.Equal(DiagnosticSeverity.Error, d.Severity));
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
        // The edge case: an inheritor introduces its own terminal generic with [TypePreset]. The
        // generated terminal stage must expose both the free-generic flavour (generic supplied
        // explicitly) and the pre-applied preset flavour, without TFG0004 firing for the new generic.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("InheritedPresetTerminalDefinition"));

        Assert.False(run.Diagnostics.Any(d => d.Id is "TFG0004" or "TFG0005"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        // Free flavour: the terminal generic is declared explicitly and its constraint is carried.
        Assert.Contains("Accumulate<TWarm>(", all);
        Assert.Contains("Build<TValue, TKey, TWarm>", all);
        Assert.Contains("where TWarm : struct", all);

        // Preset flavour: the terminal generic is closed by the constraint interface.
        Assert.Contains("Accumulate(global::Steelax.TypeForge.Generator.Tests.Common.Fuse<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options, global::Steelax.TypeForge.Generator.Tests.Common.IFactory<TKey, TValue, global::Steelax.TypeForge.Generator.Tests.Common.RestrictedStruct<TKey>>", all);
        Assert.Contains("Build<TValue, TKey, global::Steelax.TypeForge.Generator.Tests.Common.RestrictedStruct<TKey>>", all);
    }

    [Fact]
    public void InheritedConstructFor_WithEmptyTerminalStepWith_LandsNewMembersOnLastStage()
    {
        // The primary's terminal build stage is the empty "End" pattern; the inheritor's own new
        // argument and generic (with [TypePreset]) land on the same last stage.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("EndPresetMultiDefinition"));

        Assert.False(run.Diagnostics.Any(d => d.Id is "TFG0001" or "TFG0004" or "TFG0005"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        // Primary: the terminal is the End() pattern — its own arguments are the non-StepFor ones.
        Assert.Contains("End<TValue>(global::Steelax.TypeForge.Generator.Tests.Common.Fuse<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options)", all);
        Assert.Contains("Build<TValue, TKey, THasher>", all);

        // Inheritor: the new argument and generic land on the same stage.
        Assert.Contains("End<TValue, TWarm>(global::Steelax.TypeForge.Generator.Tests.Common.Fuse<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options, global::Steelax.TypeForge.Generator.Tests.Common.IFactory<TKey, TValue, TWarm>", all);
        Assert.Contains("where TWarm : struct", all);
        Assert.Contains("Build<TValue, TKey, THasher, TWarm>", all);

        // Inheritor preset flavour: TWarm is closed by its constraint interface.
        Assert.Contains("End<TValue>(global::Steelax.TypeForge.Generator.Tests.Common.Fuse<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options, global::Steelax.TypeForge.Generator.Tests.Common.IFactory<TKey, TValue, global::Steelax.TypeForge.Generator.Tests.Common.SecondRestrictedStruct<TKey>>", all);
        Assert.Contains("Build<TValue, TKey, THasher, global::Steelax.TypeForge.Generator.Tests.Common.SecondRestrictedStruct<TKey>>", all);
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
    public void InheritedConstructFor_DoneWith_RenamesOwnTerminal()
    {
        // [DoneWith] on an inheritor (the primary has no [SealWith]) renames its own terminal method.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("TerminalNameOverrideDefinition"));

        Assert.False(run.Diagnostics.Any(d => d.Id is "TFG0002" or "TFG0003" or "TFG0004" or "TFG0005"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        Assert.Contains("WarmAccumulate<TWarm>(global::Steelax.TypeForge.Generator.Tests.Common.Fuse<TValue> left", all);
        Assert.Contains("LeftOptions(global::Steelax.TypeForge.Generator.Tests.Common.Fuse<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options)", all);
    }

    [Fact]
    public void InheritedConstructFor_StepWith_ReportsError()
    {
        // [StepWith] is forbidden on inherited methods entirely (TFG0004).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("InvalidTerminalNameOverrideDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0004").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void InheritedConstructFor_SealWith_ExtendsChain()
    {
        // The chain is sealed: each path enters the shared trailing "undefined" stage (LeftOptions)
        // with its own arguments, then exits through its own strictly-empty terminal.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("HigherTerminalNameDefinition"));

        Assert.False(run.Diagnostics.Any(d => d.Id is "TFG0002" or "TFG0003" or "TFG0004" or "TFG0005" or "TFG0006"), string.Join(";", run.Diagnostics.Select(d => d.ToString())));

        var all = string.Join("\n---\n", run.GeneratedTrees.Select(t => t.GetText(TestContext.Current.CancellationToken).ToString()));

        Assert.Contains("Accumulate(global::Steelax.TypeForge.Generator.Tests.Common.IFactory<TKey, TValue> pairFactory)", all);

        // The trailing "undefined" stage is entered per path with the same shared name.
        Assert.Contains("LeftOptions<TWarm>(global::Steelax.TypeForge.Generator.Tests.Common.Fuse<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options)", all);
        Assert.Contains("LeftOptions<TWarm>(global::Steelax.TypeForge.Generator.Tests.Common.Fuse<TValue> left, global::Steelax.TypeForge.Generator.Tests.Common.IFactory<TKey, TValue, TWarm> warmFactory, global::Steelax.TypeForge.Generator.Tests.Common.CustomOptions options)", all);

        // The sealed terminals are strictly empty.
        Assert.Contains("Sealed()", all);
        Assert.Contains("AsDog()", all);
        Assert.Contains("AsCat()", all);
    }

    [Fact]
    public void InheritedConstructFor_MismatchedTerminalsOnExtendedStage_ReportsError()
    {
        // Inheritors sharing an extended terminal stage are polymorphic terminals: their terminal
        // arguments and generics must coincide, otherwise TFG0006 (error) is emitted.
        var run = RunGenerator(CommonSource, GetNoCompilationSource("TerminalShapeMismatchDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0006").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }

    [Fact]
    public void InheritedConstructFor_DoneWith_WhenPrimarySealed_ReportsError()
    {
        // When the primary seals the terminal with [SealWith], [DoneWith] on an inheritor is forbidden
        // (TFG0004).
        var run = RunGenerator(CommonSource, GetNoCompilationSource("InvalidHigherTerminalNameDefinition"));

        var diagnostics = run.Diagnostics.Where(static d => d.Id == "TFG0004").ToArray();
        Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Error, diagnostics[0].Severity);
    }
}
