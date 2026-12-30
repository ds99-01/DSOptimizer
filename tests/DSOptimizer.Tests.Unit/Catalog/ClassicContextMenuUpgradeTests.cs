using System.Collections.Generic;
using System.Linq;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Unit.Engine;
using Xunit;

namespace DSOptimizer.Tests.Unit.Catalog;

/// <summary>
/// Klasyczne menu po aktualizacji programu: do 4.0.8 pozycja zapisywała tylko pierwszy klucz, teraz zapisuje dwa. Wpis journala
/// ze starej wersji ma zostać uzupełniony o drugi klucz, a cofnięcie ma przywrócić stan sprzed pierwszej zmiany.
/// </summary>
public class ClassicContextMenuUpgradeTests
{
    private const string Id = "ux.classic-context-menu";
    private const string Old = "{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
    private const string New = "{51668040-5e31-4023-bbe3-149163bd80f1}";

    private static readonly RegValue Empty = RegValue.FromString(string.Empty);

    private static TweakDefinition Current() => CatalogLoader.Load(BuiltInCatalog.Sources).Definitions.Single(d => d.Id == Id);

    private static TweakDefinition From408() => Current() with { Registry = Current().Registry.Take(1).ToList() };

    private static string ClsidKey(EngineFixture f, string clsid) => $@"HKU\{f.User.Sid}\Software\Classes\CLSID\{clsid}";

    private static string Key(EngineFixture f, string clsid) => ClsidKey(f, clsid) + @"\InprocServer32";

    [Fact]
    public void Upgrade_From408_IsPartialAndReportedByGuard()
    {
        var f = new EngineFixture();
        var engine = f.CreateEngine();
        Assert.Equal(TweakOutcome.Applied, engine.Apply(From408()).Outcome);

        Assert.Equal(DetectionState.Partial, engine.Detect(Current()));

        var states = new Dictionary<string, DetectionState> { [Id] = DetectionState.Partial };
        Assert.Equal(new[] { Id }, SettingsDrift.Compute(f.Journal.Current, new[] { Current() }, states, f.User.Sid, f.Clock.UtcNow));
    }

    [Fact]
    public void Upgrade_Reapply_AddsSecondKeyAndKeepsFirstBaseline()
    {
        var f = new EngineFixture();
        var engine = f.CreateEngine();
        engine.Apply(From408());

        Assert.Equal(TweakOutcome.Applied, engine.Apply(Current()).Outcome);

        Assert.Equal(Empty, f.Registry.Get(Key(f, Old), string.Empty));
        Assert.Equal(Empty, f.Registry.Get(Key(f, New), string.Empty));
        var entry = Assert.Single(f.Journal.Current.Entries);
        Assert.Equal(2, entry.Baseline.Count);
        Assert.All(entry.Baseline, record => Assert.Equal(RegValue.Absent, record.Value));
    }

    [Fact]
    public void Upgrade_UndoAfterReapply_RemovesBothKeys()
    {
        var f = new EngineFixture();
        var engine = f.CreateEngine();
        engine.Apply(From408());
        engine.Apply(Current());
        Assert.Equal(ReadStatus.Found, f.Registry.KeyStatus(Key(f, Old)));
        Assert.Equal(ReadStatus.Found, f.Registry.KeyStatus(Key(f, New)));

        var result = engine.Undo(Current());

        Assert.Equal(TweakOutcome.Undone, result.Outcome);
        Assert.Empty(result.Warnings);
        Assert.Equal(DetectionState.NotApplied, result.FinalState);
        Assert.Equal(ReadStatus.NotFound, f.Registry.KeyStatus(ClsidKey(f, Old)));
        Assert.Equal(ReadStatus.NotFound, f.Registry.KeyStatus(ClsidKey(f, New)));
    }

    [Fact]
    public void Upgrade_UndoWithoutReapply_RestoresStateBeforeFirstChange()
    {
        var f = new EngineFixture();
        var engine = f.CreateEngine();
        engine.Apply(From408());

        Assert.Equal(TweakOutcome.Undone, engine.Undo(Current()).Outcome);

        Assert.Equal(ReadStatus.NotFound, f.Registry.KeyStatus(ClsidKey(f, Old)));
        Assert.Equal(ReadStatus.NotFound, f.Registry.KeyStatus(ClsidKey(f, New)));
        Assert.DoesNotContain(f.Registry.WriteLog, line => line.Contains(New));
    }

    [Fact]
    public void Apply_WhenNewKeyExistedBefore_UndoKeepsIt()
    {
        var f = new EngineFixture();
        f.Registry.Set(Key(f, New), string.Empty, Empty);
        var engine = f.CreateEngine();

        Assert.Equal(TweakOutcome.Applied, engine.Apply(Current()).Outcome);
        Assert.Equal(TweakOutcome.Undone, engine.Undo(Current()).Outcome);

        Assert.Equal(ReadStatus.NotFound, f.Registry.KeyStatus(ClsidKey(f, Old)));
        Assert.Equal(ReadStatus.Found, f.Registry.KeyStatus(Key(f, New)));
        Assert.Equal(Empty, f.Registry.Get(Key(f, New), string.Empty));
    }
}
