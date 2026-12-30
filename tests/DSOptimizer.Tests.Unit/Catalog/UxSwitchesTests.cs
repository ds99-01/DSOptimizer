using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Unit.Engine;
using DSOptimizer.Tests.Unit.Support;
using Xunit;

namespace DSOptimizer.Tests.Unit.Catalog;

/// <summary>Przełączniki Eksploratora i paska zadań: jedna wartość DWORD na pozycję, nic sugerowanego, cofnięcie do stanu sprzed zmiany.</summary>
public class UxSwitchesTests
{
    private const string Advanced = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string Search = @"HKCU\Software\Microsoft\Windows\CurrentVersion\Search";

    /// <summary>Wartości domyślnej nie ma w rejestrze (w katalogu „&lt;RemoveEntry&gt;”).</summary>
    private const int Removed = -1;

    /// <summary>Id, klucz, nazwa wartości, wartość docelowa i domyślna z odczytu czystego Home i Pro.</summary>
    public static TheoryData<string, string, string, int, int> Switches => new()
    {
        { "ux.file-extensions", Advanced, "HideFileExt", 0, 1 },
        { "ux.hidden-files", Advanced, "Hidden", 1, 2 },
        { "ux.explorer-this-pc", Advanced, "LaunchTo", 1, Removed },
        { "ux.taskbar-left", Advanced, "TaskbarAl", 0, Removed },
        { "ux.taskbar-task-view", Advanced, "ShowTaskViewButton", 0, Removed },
        { "ux.taskbar-search", Search, "SearchboxTaskbarMode", 0, 2 },
    };

    private static TweakDefinition Get(string id) => CatalogLoader.Load(BuiltInCatalog.Sources).Definitions.Single(d => d.Id == id);

    private static RegValue DWord(int value) => value == Removed ? RegValue.Absent : RegValue.FromDWord((uint)value);

    private static string UserKey(EngineFixture f, string path) => $@"HKU\{f.User.Sid}" + path.Substring("HKCU".Length);

    private static string Doc(string id, params string[] directory)
        => File.ReadAllText(RepoRoot.Combine(directory.Append(id + ".md").ToArray()), Encoding.UTF8);

    private static EngineFixture WithValue(string path, string name, RegValue value)
    {
        var f = new EngineFixture();
        f.Registry.CreateKey(UserKey(f, path));
        if (value != RegValue.Absent)
        {
            f.Registry.Set(UserKey(f, path), name, value);
        }

        return f;
    }

    [Theory]
    [MemberData(nameof(Switches))]
    public void Switch_WritesExactlyOneUserDword(string id, string path, string name, int value, int original)
    {
        var def = Get(id);
        Assert.Equal(TweakKind.Tweak, def.Kind);
        Assert.Equal("ux", def.Category);
        Assert.Equal(TweakScope.User, def.Scope);
        Assert.Equal(RiskLevel.Safe, def.Risk);
        Assert.True(def.Reversible);
        Assert.Null(def.Script);
        Assert.Empty(def.Services);
        var entry = Assert.Single(def.Registry);
        Assert.Equal(path, entry.Path);
        Assert.Equal(name, entry.Name);
        Assert.Equal(DWord(value), entry.Value);
        Assert.Equal(DWord(original), entry.Original);
        Assert.Empty(CatalogValidator.Validate(new[] { def }));
    }

    [Theory]
    [MemberData(nameof(Switches))]
    public void Switch_IsNotSuggestedAndNeedsNoReboot(string id, string path, string name, int value, int original)
    {
        _ = (path, name, value, original);
        var def = Get(id);
        Assert.False(def.Suggested);
        Assert.False(def.RequiresReboot);
        Assert.Null(def.Editions);
    }

    [Fact]
    public void ProtectedSystemFiles_AreNeverTouched()
    {
        const string name = "ShowSuperHidden";
        var definitions = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions;
        Assert.DoesNotContain(definitions.SelectMany(d => d.Registry), e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            definitions.Where(d => d.Script is not null).SelectMany(d => new[] { d.Script!.Apply, d.Script.Undo, d.Script.Detect, d.Script.Capture }),
            script => script is not null && script.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
        Assert.Contains("Ustawienie chronionych plików systemowych się nie zmienia.", Get("ux.hidden-files").Summary, StringComparison.Ordinal);
        Assert.Contains("Bez zmian zostaje `ShowSuperHidden` w tym samym kluczu, czyli pokazywanie chronionych plików systemowych.", Doc("ux.hidden-files", "docs", "tweaks"), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Switches))]
    public void Undo_AfterUserSwitchedBackInWindows_ClosesEntryAndGuard(string id, string path, string name, int value, int original)
    {
        // Użytkownik zastosował pozycję, a potem sam wrócił w Ustawieniach: baner strażnika znika dopiero po cofnięciu wpisu w historii.
        var def = Get(id);
        var f = WithValue(path, name, DWord(original));
        var engine = f.CreateEngine();
        Assert.Equal(DetectionState.NotApplied, engine.Detect(def));
        Assert.Equal(TweakOutcome.Applied, engine.Apply(def).Outcome);
        Assert.Equal(DWord(value), f.Registry.Get(UserKey(f, path), name));
        f.Registry.Set(UserKey(f, path), name, DWord(original == Removed ? (value == 0 ? 1 : 2) : original));
        var state = engine.Detect(def);
        Assert.Equal(DetectionState.NotApplied, state);
        Assert.Equal(new[] { id }, Drift(f, def, state));

        Assert.Equal(TweakOutcome.Undone, engine.Undo(def).Outcome);

        Assert.Equal(DWord(original), f.Registry.Get(UserKey(f, path), name));
        Assert.Empty(Drift(f, def, engine.Detect(def)));
    }

    [Theory]
    [MemberData(nameof(Switches))]
    public void AlreadySet_IsNotJournaled_AndUndoSetsWindowsDefault(string id, string path, string name, int value, int original)
    {
        var def = Get(id);
        var f = WithValue(path, name, DWord(value));
        var engine = f.CreateEngine();
        Assert.Equal(TweakOutcome.AlreadyApplied, engine.Apply(def).Outcome);
        Assert.Empty(f.Journal.Current.Entries);

        Assert.Equal(TweakOutcome.UndoneFromDefaults, engine.Undo(def).Outcome);

        Assert.Equal(DWord(original), f.Registry.Get(UserKey(f, path), name));
    }

    public static TheoryData<string, RegValue> OtherStartValues => new()
    {
        { "ux.file-extensions", RegValue.FromString("0") },
        { "ux.hidden-files", RegValue.FromDWord(0) },
        { "ux.explorer-this-pc", RegValue.FromDWord(4) },
        { "ux.taskbar-search", RegValue.FromDWord(1) },
    };

    [Theory]
    [MemberData(nameof(OtherStartValues))]
    public void Undo_RestoresUsersOwnChoice_NotCatalogDefault(string id, RegValue previous)
    {
        var def = Get(id);
        var entry = def.Registry.Single();
        var f = WithValue(entry.Path, entry.Name, previous);
        var engine = f.CreateEngine();
        Assert.Equal(TweakOutcome.Applied, engine.Apply(def).Outcome);
        Assert.Equal(TweakOutcome.Undone, engine.Undo(def).Outcome);
        Assert.Equal(previous, f.Registry.Get(UserKey(f, entry.Path), entry.Name));
    }

    [Theory]
    [InlineData("ux.file-extensions")]
    [InlineData("ux.hidden-files")]
    [InlineData("ux.explorer-this-pc")]
    [InlineData("ux.taskbar-left")]
    [InlineData("ux.taskbar-task-view")]
    public void Docs_SayMicrosoftAccountSyncWasNotChecked(string id)
    {
        Assert.Contains("Nie sprawdzono, czy na koncie Microsoft synchronizacja albo przywrócenie kopii zapasowej Windows przenosi to ustawienie z innego komputera.", Doc(id, "docs", "tweaks"), StringComparison.Ordinal);
        Assert.Contains("Not checked: whether, with a Microsoft account, sync or restoring a Windows backup brings this setting over from another computer.", Doc(id, "docs", "en", "tweaks"), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Switches))]
    public void Docs_HaveMeasuredDefaultsAndObservation(string id, string path, string name, int value, int original)
    {
        _ = (path, name, value, original);
        AssertMeasured(Doc(id, "docs", "tweaks"), "czeka na pomiar", "## Wartości domyślne na świeżym 26H2", "## Obserwacja skutku");
        AssertMeasured(Doc(id, "docs", "en", "tweaks"), "waiting for the measurement", "## Defaults on a fresh 26H2", "## Observed effect");
    }

    private static void AssertMeasured(string doc, string marker, string defaultsHeading, string observationHeading)
    {
        Assert.DoesNotContain(marker, doc, StringComparison.Ordinal);
        foreach (var heading in new[] { defaultsHeading, observationHeading })
        {
            var section = doc.Substring(doc.IndexOf(heading, StringComparison.Ordinal) + heading.Length);
            var next = section.IndexOf("\n## ", StringComparison.Ordinal);
            section = next < 0 ? section : section.Substring(0, next);
            foreach (var text in new[] { "2026-12-30", "26300.10251", "Home", "Pro" })
            {
                Assert.Contains(text, section, StringComparison.Ordinal);
            }
        }
    }

    [Theory]
    [InlineData("ux.file-extensions")]
    [InlineData("ux.hidden-files")]
    public void FileSwitches_TellUserToPressF5(string id)
    {
        var def = Get(id);
        Assert.Equal(new[] { "Pulpit i otwarte okna folderów pokażą zmianę po naciśnięciu F5." }, def.Notes);
        Assert.Contains("nowe okno folderu pokazało zmianę od razu", Doc(id, "docs", "tweaks"), StringComparison.Ordinal);
    }

    [Fact]
    public void TaskbarLeft_SaysThatWidgetsButtonMoves()
        => Assert.Equal(new[] { "Przycisk widżetów przechodzi na prawą stronę paska." }, Get("ux.taskbar-left").Notes);

    private static IReadOnlyList<string> Drift(EngineFixture f, TweakDefinition def, DetectionState state)
        => SettingsDrift.Compute(f.Journal.Current, new[] { def }, new Dictionary<string, DetectionState> { [def.Id] = state }, f.User.Sid, f.Clock.UtcNow);
}
