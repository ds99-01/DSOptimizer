using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Unit.Engine;
using Xunit;

namespace DSOptimizer.Tests.Unit.Gui;

public class PendingEffectsTests
{
    private static TweakResult Item(string id, TweakOutcome outcome, EffectAfter? effect = EffectAfter.ExplorerRestart)
        => new() { TweakId = id, Outcome = outcome, EffectAfter = effect };

    private static GuiOperationReport Single(GuiOperation operation, TweakResult result)
        => new() { TweakId = result.TweakId, Operation = operation, Result = result };

    private static GuiOperationReport Batch(GuiOperation operation, params TweakResult[] results)
        => new() { TweakId = "seria", Operation = operation, Batch = new BatchResult { Results = results } };

    private static GuiOperationReport Applied(string id, EffectAfter effect = EffectAfter.ExplorerRestart)
        => Single(GuiOperation.Apply, Item(id, TweakOutcome.Applied, effect));

    private static GuiOperationReport Undone(string id) => Single(GuiOperation.Undo, Item(id, TweakOutcome.Undone));

    private static GuiOperationReport Restart(TweakOutcome outcome)
        => Single(GuiOperation.Execute, Item(PendingEffects.RestartExplorerId, outcome, null));

    private static PendingEffects After(params GuiOperationReport[] reports)
    {
        var pending = new PendingEffects();
        foreach (var report in reports)
        {
            pending.Apply(report);
        }

        return pending;
    }

    [Fact]
    public void PendingEffects_ApplyThenUndo_NothingWaits()
        => Assert.Equal(0, After(Applied("a.b"), Undone("a.b")).ExplorerCount);

    [Fact]
    public void PendingEffects_UndoThenApply_NothingWaits()
        => Assert.Equal(0, After(Undone("a.b"), Applied("a.b")).ExplorerCount);

    [Fact]
    public void PendingEffects_SameReportTwice_StillWaits()
    {
        var report = Undone("a.b");
        Assert.Equal(1, After(report, report).ExplorerCount);
    }

    [Fact]
    public void PendingEffects_ApplyTwice_StillWaits()
    {
        Assert.Equal(1, After(Applied("a.b"), Applied("a.b")).ExplorerCount);
        Assert.Equal(1, After(Applied("a.b"), Single(GuiOperation.Apply, Item("a.b", TweakOutcome.AlreadyApplied, null))).ExplorerCount);
    }

    [Fact]
    public void PendingEffects_RestartExecuted_ClearsExplorerOnly()
    {
        var pending = After(Applied("a.b"), Applied("a.c", EffectAfter.SignIn), Restart(TweakOutcome.Executed));

        Assert.Equal(0, pending.ExplorerCount);
        Assert.Equal(1, pending.SignInCount);
    }

    [Fact]
    public void PendingEffects_UndoAfterRestart_WaitsAgain()
        => Assert.Equal(1, After(Applied("a.b"), Restart(TweakOutcome.Executed), Undone("a.b")).ExplorerCount);

    [Fact]
    public void PendingEffects_RestartFailed_KeepsWaiting()
        => Assert.Equal(1, After(Applied("a.b"), Restart(TweakOutcome.Failed)).ExplorerCount);

    [Fact]
    public void PendingEffects_BatchWithFailedItem_CountsOnlySucceeded()
    {
        var pending = After(Batch(
            GuiOperation.Apply,
            Item("a.b", TweakOutcome.Applied),
            Item("a.c", TweakOutcome.FailedRolledBack),
            Item("a.d", TweakOutcome.Applied, null)));

        Assert.Equal(1, pending.ExplorerCount);
    }

    /// <summary>
    /// Aktualizacja z 4.0.8: część ustawień działała już przed tą sesją, więc cofnięcie wszystkiego nie wraca do stanu,
    /// który Eksplorator zna – dalej czeka na jego restart.
    /// </summary>
    [Fact]
    public void PendingEffects_StartedFromPartial_OppositeDirectionStillWaits()
    {
        Assert.Equal(1, After(FromPartial(Applied("a.b")), Undone("a.b")).ExplorerCount);
        Assert.Equal(1, After(FromPartial(Undone("a.b")), Applied("a.b")).ExplorerCount);
        Assert.Equal(1, After(FromPartial(Applied("a.b")), Undone("a.b"), Applied("a.b"), Undone("a.b")).ExplorerCount);
        Assert.Equal(1, After(FromPartial(Applied("a.b", EffectAfter.SignIn)), Single(GuiOperation.Undo, Item("a.b", TweakOutcome.Undone, EffectAfter.SignIn))).SignInCount);
    }

    [Fact]
    public void PendingEffects_StartedFromPartial_RestartForgetsIt()
    {
        var pending = After(FromPartial(Applied("a.b")), Restart(TweakOutcome.Executed));
        Assert.Equal(0, pending.ExplorerCount);

        pending.Apply(Undone("a.b"));
        pending.Apply(Applied("a.b"));

        Assert.Equal(0, pending.ExplorerCount);
    }

    /// <summary>Prawdziwy silnik z rejestrem w pamięci: jedna z dwóch wartości stoi sprzed sesji.</summary>
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void PendingEffects_RealSession_ReapplyThenUndo(bool partialBefore, int expected)
    {
        var f = new EngineFixture();
        var tweak = TestTweaks.TwoValues() with { EffectAfter = EffectAfter.ExplorerRestart };
        if (partialBefore)
        {
            f.Registry.Set(tweak.Registry[0].Path, tweak.Registry[0].Name, tweak.Registry[0].Value);
        }

        var session = new GuiSession(new LoadedCatalog(new[] { tweak }, "sha256:test"), f.CreateServices());
        var pending = new PendingEffects();
        pending.Apply(session.RunBatch(new[] { tweak.Id }, GuiOperation.Apply, confirmed: true));
        Assert.Equal(1, pending.ExplorerCount);

        pending.Apply(session.Run(tweak.Id, GuiOperation.Undo, confirmed: true));

        Assert.Equal(expected, pending.ExplorerCount);
    }

    [Fact]
    public void PartialBefore_OnlyForItemsWithEffectAfter()
    {
        var f = new EngineFixture();
        var tweak = TestTweaks.TwoValues();
        f.Registry.Set(tweak.Registry[0].Path, tweak.Registry[0].Name, tweak.Registry[0].Value);

        var plain = new GuiSession(new LoadedCatalog(new[] { tweak }, "sha256:test"), f.CreateServices());
        Assert.Empty(plain.Run(tweak.Id, GuiOperation.Apply, confirmed: true).PartialBefore);
    }

    private static GuiOperationReport FromPartial(GuiOperationReport report)
        => new() { TweakId = report.TweakId, Operation = report.Operation, Result = report.Result, PartialBefore = new[] { report.TweakId } };

    [Fact]
    public void PendingEffects_LocalRefusal_ChangesNothing()
        => Assert.Equal(1, After(Applied("a.b"), new GuiOperationReport { TweakId = "a.b", Operation = GuiOperation.Undo }).ExplorerCount);
}
