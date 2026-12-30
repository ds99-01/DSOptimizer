using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Journal;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Unit.Engine;
using DSOptimizer.Tests.Unit.Fakes;
using DSOptimizer.Tests.Unit.Support;
using Xunit;

namespace DSOptimizer.Tests.Unit.Gui;

public class GuiSessionHistoryTests
{
    private static readonly DateTimeOffset Boot = new(2026, 10, 20, 8, 0, 0, TimeSpan.Zero);
    private const string Me = "S-1-5-21-1000";

    private sealed class Names : IAccountNames
    {
        private readonly Func<string, string?> _resolve;

        public Names(Func<string, string?> resolve) => _resolve = resolve;

        public string? NameOf(string sid) => _resolve(sid);
    }

    private static TweakDefinition UserTweak() => TestTweaks.TwoValues("hist.user") with { Scope = TweakScope.User, Title = "Tytuł" };

    private static GuiSession Session(EngineFixture f)
        => new(new LoadedCatalog(new[] { UserTweak() }, "sha256:test"), f.CreateServices());

    private static void AddEntry(EngineFixture f, string sid, DateTimeOffset appliedAt)
    {
        var entry = new JournalEntry
        {
            EntryId = Guid.NewGuid(),
            TweakId = "hist.user",
            UserSid = sid,
            Status = JournalEntryStatus.Active,
            AppliedAt = appliedAt,
        };
        entry.Events.Add(new JournalEvent { At = appliedAt, Action = "apply", Outcome = "Applied" });
        var doc = new JournalDocument();
        doc.Entries.Add(entry);
        f.Journal.Save(doc);
    }

    [Fact]
    public void LoadHistory_ReadsJournalAndCurrentSid()
    {
        var f = new EngineFixture();
        f.User.Sid = Me;
        AddEntry(f, Me, Boot);

        var snapshot = Session(f).LoadHistory(Boot, Boot, new Names(sid => "Ola"));

        Assert.Null(snapshot.Warning);
        var entry = Assert.Single(snapshot.Entries);
        Assert.Equal("Ola", entry.AccountText);
        Assert.True(entry.IsActive);
        Assert.Null(entry.UndoBlockedReason);
    }

    [Fact]
    public void LoadHistory_OtherAccount_BlocksUndo()
    {
        var f = new EngineFixture();
        f.User.Sid = Me;
        AddEntry(f, "S-1-5-21-2000", Boot);

        var snapshot = Session(f).LoadHistory(Boot, Boot, new Names(sid => "Ktos"));

        Assert.NotNull(Assert.Single(snapshot.Entries).UndoBlockedReason);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LoadHistory_JournalThrows_EmptyWithWarning(bool contractException)
    {
        var f = new EngineFixture();
        if (contractException)
        {
            f.Journal.FailLoad = true;
        }
        else
        {
            f.Journal.LoadException = new InvalidOperationException("boom");
        }

        var snapshot = Session(f).LoadHistory(Boot, Boot, new Names(_ => null));

        Assert.Empty(snapshot.Entries);
        Assert.StartsWith("Nie udało się odczytać historii zmian: ", snapshot.Warning, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadHistory_LoadWarning_Passed()
    {
        var f = new EngineFixture();
        f.Journal.LoadWarning = "uszkodzony plik odłożony";
        AddEntry(f, Me, Boot);

        var snapshot = Session(f).LoadHistory(Boot, Boot, new Names(_ => null));

        Assert.Equal("uszkodzony plik odłożony", snapshot.Warning);
        Assert.Single(snapshot.Entries);
    }

    [Fact]
    public void LoadHistory_UnknownBoot_UsesSessionStart()
    {
        var f = new EngineFixture();
        f.User.Sid = Me;
        var tweak = TestTweaks.TwoValues("hist.user") with { Scope = TweakScope.User, RequiresReboot = true };
        var session = new GuiSession(new LoadedCatalog(new[] { tweak }, "sha256:test"), f.CreateServices());
        var entry = new JournalEntry { EntryId = Guid.NewGuid(), TweakId = "hist.user", UserSid = Me, Status = JournalEntryStatus.PendingReboot, AppliedAt = Boot };
        entry.Events.Add(new JournalEvent { At = Boot, Action = "apply", Outcome = "PendingReboot" });
        var doc = new JournalDocument();
        doc.Entries.Add(entry);
        f.Journal.Save(doc);

        var afterSessionStart = session.LoadHistory(null, Boot.AddMinutes(10), new Names(_ => "Ola"));
        var beforeSessionStart = session.LoadHistory(null, Boot.AddMinutes(-10), new Names(_ => "Ola"));

        Assert.Equal(HistoryState.Active, Assert.Single(afterSessionStart.Entries).State);
        Assert.Equal(HistoryState.PendingReboot, Assert.Single(beforeSessionStart.Entries).State);
    }

    [Fact]
    public void LoadHistory_NameResolverThrows_ShowsSid()
    {
        var f = new EngineFixture();
        f.User.Sid = Me;
        AddEntry(f, Me, Boot);

        var snapshot = Session(f).LoadHistory(Boot, Boot, new Names(_ => throw new InvalidOperationException("lsa")));

        Assert.Null(snapshot.Warning);
        Assert.Equal(Me, Assert.Single(snapshot.Entries).AccountText);
    }

    [Fact]
    public async Task LoadHistory_DuringOperation_WaitsForLock()
    {
        var f = new EngineFixture();
        var toggle = new ToggleScript();
        toggle.Register(f.Scripts);
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        f.Scripts.On("APPLY", _ =>
        {
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(30)));
            toggle.Applied = true;
            return FakeScriptRunner.Result(0);
        });
        var session = new GuiSession(new LoadedCatalog(new[] { TestTweaks.Scripted() }, "sha256:test"), f.CreateServices());

        var running = Task.Run(() => session.Run("test.script", GuiOperation.Apply, confirmed: true));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(30)));
        var loading = Task.Run(() => session.LoadHistory(Boot, Boot, new Names(_ => null)));

        Assert.NotSame(loading, await Task.WhenAny(loading, Task.Delay(300)));

        release.Set();
        await running;
        var snapshot = await loading;
        Assert.Null(snapshot.Warning);
        Assert.NotEmpty(snapshot.Entries);
    }

    /// <summary>Odczyt historii w tle trwa milisekundy: operacja z tej chwili czeka na jego koniec, zamiast przepaść z „Trwa inna operacja”.</summary>
    [Fact]
    public async Task Run_DuringHistoryRead_WaitsAndRuns()
    {
        var f = new EngineFixture();
        var toggle = new ToggleScript();
        toggle.Register(f.Scripts);
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var first = true;
        f.Journal.Loading = () =>
        {
            if (!first)
            {
                return;
            }

            first = false;
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(30)));
        };
        var session = new GuiSession(new LoadedCatalog(new[] { TestTweaks.Scripted() }, "sha256:test"), f.CreateServices());

        var loading = Task.Run(() => session.LoadHistory(Boot, Boot, new Names(_ => null)));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(30)));
        var running = Task.Run(() => session.Run("test.script", GuiOperation.Apply, confirmed: true));
        var finishedEarly = await Task.WhenAny(running, Task.Delay(100)) == running;
        release.Set();
        await loading;
        var report = await running;

        Assert.False(finishedEarly);
        Assert.NotNull(report.Result);
        Assert.True(toggle.Applied);
    }

    /// <summary>Detekcja to praca, a nie krótki odczyt: operacja z tej chwili dostaje odmowę od razu.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Run_DuringDetection_RefusedAtOnce(bool all)
    {
        var f = new EngineFixture();
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        f.Scripts.On("DETECT", _ =>
        {
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(30)));
            return FakeScriptRunner.Result(0, "NotApplied");
        });
        var session = new GuiSession(new LoadedCatalog(new[] { TestTweaks.Scripted() }, "sha256:test"), f.CreateServices());

        var detecting = Task.Run(() =>
        {
            if (all)
            {
                session.DetectAll();
            }
            else
            {
                session.Detect("test.script");
            }
        });
        Assert.True(entered.Wait(TimeSpan.FromSeconds(30)));

        // Detekcja stoi do release.Set() niżej, więc powrót z Run oznacza odmowę bez czekania na nią.
        var report = session.Run("test.script", GuiOperation.Apply, confirmed: true);
        release.Set();
        await detecting;

        Assert.Null(report.Result);
        Assert.Equal("Trwa inna operacja – nic nie zmieniono.", Assert.Single(report.Lines).Text);
    }

    [Fact]
    public void PendingReboot_IncludesAppRemovalTitles_WithoutIds()
    {
        var f = new EngineFixture();
        f.User.Sid = Me;
        var entry = new JournalEntry
        {
            EntryId = Guid.NewGuid(),
            Kind = JournalEntry.AppRemovalKind,
            Title = "Wiadomości",
            TweakId = "appx:Microsoft.BingNews_8wekyb3d8bbwe",
            UserSid = Me,
            Status = JournalEntryStatus.PendingReboot,
            AppliedAt = Boot + TimeSpan.FromMinutes(5),
        };
        entry.Events.Add(new JournalEvent { At = Boot + TimeSpan.FromMinutes(5), Action = "remove-app", Outcome = "Removed" });
        var doc = new JournalDocument();
        doc.Entries.Add(entry);
        f.Journal.Save(doc);
        var session = Session(f);

        var status = session.PendingReboot(Boot, Boot);

        Assert.Empty(status.Ids);
        Assert.Empty(status.UndoneIds);
        Assert.Equal(new[] { "Wiadomości" }, status.Titles);
        Assert.Empty(session.PendingReboot(Boot + TimeSpan.FromMinutes(10), Boot).Titles);
    }

    [Fact]
    public void PendingReboot_IncludesAppInstallTitles_WithoutIds()
    {
        var f = new EngineFixture();
        f.User.Sid = Me;
        var entry = new JournalEntry
        {
            EntryId = Guid.NewGuid(),
            Kind = JournalEntry.AppInstallKind,
            Title = "7-Zip",
            TweakId = "install.7zip",
            UserSid = Me,
            Status = JournalEntryStatus.PendingReboot,
            AppliedAt = Boot + TimeSpan.FromMinutes(5),
        };
        entry.Events.Add(new JournalEvent { At = Boot + TimeSpan.FromMinutes(5), Action = "install-app", Outcome = "Installed" });
        var doc = new JournalDocument();
        doc.Entries.Add(entry);
        f.Journal.Save(doc);
        var session = Session(f);

        var status = session.PendingReboot(Boot, Boot);

        Assert.Empty(status.Ids);
        Assert.Equal(new[] { "7-Zip" }, status.Titles);
        Assert.Empty(session.PendingReboot(Boot + TimeSpan.FromMinutes(10), Boot).Titles);
    }

    // --- pozycja wycofana z katalogu (RetiredTweaks): w sesji tylko Historia zmian i „Cofnij” jednej pozycji ---

    [Fact]
    public void Retired_LoadHistory_ShowsUndoableEntry_ButListDoesNotHaveIt()
    {
        var f = GameDvrJournal.Applied();
        var session = Session(f);

        var entry = Assert.Single(session.LoadHistory(Boot, Boot, new Names(_ => "Ola")).Entries);

        Assert.Equal("Zablokuj nagrywanie i transmisję gier na całym komputerze", entry.Title);
        Assert.Equal("cały komputer", entry.AccountText);
        Assert.NotNull(entry.RetiredNote);
        Assert.True(entry.IsActive);
        Assert.Null(entry.UndoBlockedReason);
        Assert.DoesNotContain(session.Categories.SelectMany(category => category.Items), item => item.Id == GameDvrJournal.Id);
        Assert.DoesNotContain(GameDvrJournal.Id, session.DetectAll().Keys);
        Assert.Empty(session.PendingReboot(Boot.AddYears(-1), Boot).Ids);
    }

    [Fact]
    public void Retired_Undo_AsksThenRestoresState()
    {
        var f = GameDvrJournal.Applied();
        var session = Session(f);

        var window = session.ConfirmationForItem(GameDvrJournal.Id, GuiOperation.Undo, "ola");
        Assert.NotNull(window);
        Assert.Equal("Zablokuj nagrywanie i transmisję gier na całym komputerze", Assert.Single(window!.Items).Title);

        // Bez zgody nic się nie dzieje.
        Assert.Null(session.Run(GameDvrJournal.Id, GuiOperation.Undo, confirmed: false).Result);
        Assert.Empty(f.Registry.WriteLog);

        var report = session.Run(GameDvrJournal.Id, GuiOperation.Undo, confirmed: true);

        Assert.Equal(TweakOutcome.Undone, report.Result!.Outcome);
        Assert.False(f.Registry.Get(GameDvrJournal.Path, GameDvrJournal.Name).Exists);
        Assert.False(f.Registry.HasKey(GameDvrJournal.Path));
        Assert.True(f.Registry.HasKey(GameDvrJournal.ParentPath));
        Assert.DoesNotContain(GameDvrJournal.Id, report.Refreshed.Keys);
        var entry = Assert.Single(session.LoadHistory(Boot, Boot, new Names(_ => "Ola")).Entries);
        Assert.Equal(HistoryState.Undone, entry.State);
        Assert.False(entry.IsActive);
    }

    /// <summary>Zastosowanie, serie, detekcja i naprawy nie widzą wycofanej pozycji: nieznane id, jak przed zmianą, i zero zapisów.</summary>
    [Fact]
    public void Retired_EverythingButSingleUndo_ThrowsAndWritesNothing()
    {
        var f = GameDvrJournal.Applied();
        var session = Session(f);
        var saves = f.Journal.SaveCount;
        var ids = new[] { GameDvrJournal.Id };

        Assert.Throws<ArgumentException>(() => session.Run(GameDvrJournal.Id, GuiOperation.Apply, confirmed: true));
        Assert.Throws<ArgumentException>(() => session.Run(GameDvrJournal.Id, GuiOperation.Execute, confirmed: true));
        Assert.Throws<ArgumentException>(() => session.ConfirmationForItem(GameDvrJournal.Id, GuiOperation.Apply, "ola"));
        Assert.Throws<ArgumentException>(() => session.RunBatch(ids, GuiOperation.Undo, confirmed: true));
        Assert.Throws<ArgumentException>(() => session.RunBatch(ids, GuiOperation.Apply, confirmed: true));
        Assert.Throws<ArgumentException>(() => session.ConfirmationForSeries(ids, GuiOperation.Undo, "ola"));
        Assert.Throws<ArgumentException>(() => session.RunAction(GameDvrJournal.Id, confirmed: true, null, CancellationToken.None));
        Assert.Throws<ArgumentException>(() => session.Detect(GameDvrJournal.Id));

        Assert.Empty(f.Registry.WriteLog);
        Assert.Equal(saves, f.Journal.SaveCount);
        Assert.Equal(RegValue.FromDWord(0), f.Registry.Get(GameDvrJournal.Path, GameDvrJournal.Name));
    }

    [Fact]
    public void Retired_IdInCatalog_CatalogWins()
    {
        var f = new EngineFixture();
        var own = TestTweaks.TwoValues(GameDvrJournal.Id) with { Title = "Z katalogu", Risk = RiskLevel.Caution };
        var session = new GuiSession(new LoadedCatalog(new[] { own }, "sha256:test"), f.CreateServices());

        Assert.Equal("Z katalogu", Assert.Single(session.ConfirmationForItem(GameDvrJournal.Id, GuiOperation.Undo, "ola")!.Items).Title);
        session.Run(GameDvrJournal.Id, GuiOperation.Undo, confirmed: true);

        Assert.NotEmpty(f.Registry.WriteLog);
        Assert.All(f.Registry.WriteLog, line => Assert.StartsWith(TestTweaks.Path, line, StringComparison.Ordinal));
    }
}
