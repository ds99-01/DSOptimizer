using System;
using System.Linq;
using System.Runtime.InteropServices;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Journal;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using DSOptimizer.Core.Operations;
using DSOptimizer.Tests.Unit.Engine;
using DSOptimizer.Tests.Unit.Fakes;
using DSOptimizer.Tests.Unit.Support;
using Xunit;

#pragma warning disable CA2201 // COMException jest tu celowo: tak zgłasza błąd schowka WPF (CLIPBRD_E_CANT_OPEN)

namespace DSOptimizer.Tests.Unit.Localization.English;

/// <summary>Teksty interfejsu (Core/Gui) po angielsku: całe zdania, liczebniki 1 i 2, rozpoznawanie własnych komunikatów.</summary>
public class GuiEnglishTests
{
    private static readonly DateTimeOffset T0 = new(2026, 10, 28, 10, 0, 0, TimeSpan.Zero);

    private static SeriesItem Item(string id, string title)
        => new(id, title, RiskLevel.Safe, "", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<SeriesFact>());

    private static SeriesConfirmation Confirmation(GuiOperation operation, bool restorePoint, int items)
        => new(
            operation,
            "t",
            "s",
            Array.Empty<SeriesFact>(),
            Enumerable.Range(1, items).Select(i => Item("id" + i, "Item " + i)).ToList(),
            "p",
            restorePoint);

    private static TweakResult Result(string id, TweakOutcome outcome, string? message = null, bool reboot = false, string[]? notRestored = null)
        => new() { TweakId = id, Outcome = outcome, Message = message, RequiresReboot = reboot, NotRestored = notRestored ?? Array.Empty<string>() };

    private static GuiOperationReport Report(params TweakResult[] results)
        => new() { TweakId = "seria", Operation = GuiOperation.Apply, Batch = new BatchResult { Results = results } };

    private static GuiSession Session(EngineFixture f, params TweakDefinition[] definitions)
        => new(new LoadedCatalog(definitions, "sha256:test"), f.CreateServices());

    private static SeriesConfirmation Build(GuiOperation operation, bool isSeries, bool restorePoint, string? userName, params TweakDefinition[] tweaks)
        => SeriesConfirmationBuilder.Build(operation, tweaks, isSeries, restorePoint, true, userName, _ => Array.Empty<PlannedChange>(), new ListLog());

    [Fact]
    public void CategoryNames_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal(
                new[]
                {
                    "Privacy and AI", "Performance", "Disk and file system", "Network and LAN", "Security and encryption",
                    "Explorer and convenience", "Repairs", "Tools", "System panels",
                },
                GuiText.CategoryOrder.Select(GuiText.CategoryName));
            Assert.Equal("custom", GuiText.CategoryName("custom"));
        }
    }

    [Fact]
    public void GroupNames_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Start, search and Widgets", GuiText.GroupName("privacy", "start"));
            Assert.Equal("Ads and suggestions", GuiText.GroupName("privacy", "ads"));
            Assert.Equal("Telemetry and diagnostics", GuiText.GroupName("privacy", "telemetry"));
            Assert.Equal("AI features", GuiText.GroupName("privacy", "ai"));
        }
    }

    [Fact]
    public void ServicePageName_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Repairs and tools", GuiText.ServicePageName);
        }
    }

    [Fact]
    public void ApplyButton_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var session = Session(new EngineFixture(), TestTweaks.TwoValues("a"), TestTweaks.TwoValues("b"), TestTweaks.TwoValues("c"));

            var window = session.ConfirmationForSeries(new[] { "a", "b", "c" }, GuiOperation.Apply, "jan")!;

            Assert.Equal("Apply (3)", window.PrimaryText);
            Assert.Equal("Apply selected", window.Title);
            Assert.Equal("3 items", window.Subtitle);
        }
    }

    [Fact]
    public void ItemsInCategories_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("1 item in 1 category", GuiText.SearchSummary(1, 1));
            Assert.Equal("5 items in 2 categories", GuiText.SearchSummary(5, 2));
            Assert.Equal("No results", GuiText.SearchSummary(0, 0));
        }
    }

    [Fact]
    public void History_StateWithReason_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Not installed", HistoryText.StateWithReason(HistoryState.InstallNotDone, null));
            Assert.Equal("Not installed – no network", HistoryText.StateWithReason(HistoryState.InstallNotDone, "no network"));
            Assert.Equal("Undone, waiting for restart", HistoryText.StateWithReason(HistoryState.UndonePendingReboot, null));
        }
    }

    [Fact]
    public void History_RetiredItem_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var snapshot = Session(GameDvrJournal.Applied(), TestTweaks.TwoValues()).LoadHistory(T0, T0, new FakeAccountNames());

            var entry = Assert.Single(snapshot.Entries);
            Assert.Equal("Block game recording and broadcasting on the whole computer", entry.Title);
            Assert.Equal("This item is no longer in the program because Microsoft says it only works on Windows 10. You can still undo the change.", entry.RetiredNote);
            Assert.Equal("No longer in the program", HistoryText.Retired);
        }
    }

    [Fact]
    public void ShortReason_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("no connection to GitHub", HistoryText.ShortReason("Not done – no connection to GitHub"));
            Assert.Equal("the uninstaller is still running", HistoryText.ShortReason("Not confirmed – the uninstaller is still running"));
            Assert.Equal("Other text", HistoryText.ShortReason("Other text"));
            Assert.Null(HistoryText.ShortReason(" "));
        }
    }

    [Fact]
    public void ShortReason_PolishStoredReason_InEnglishRun()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("brak połączenia z GitHubem", HistoryText.ShortReason("Nie wykonano – brak połączenia z GitHubem"));
            Assert.Equal("deinstalator nadal działa", HistoryText.ShortReason("Nie potwierdzono – deinstalator nadal działa"));
            Assert.Equal(
                "Not done – brak sieci",
                HistoryText.Event("install-app", "Failed", "github: rustdesk/rustdesk", "Nie wykonano – brak sieci"));
        }
    }

    [Fact]
    public void ShortReason_EnglishEntryInPolishRun()
    {
        using (L.Use(UiLanguage.Polish))
        {
            Assert.Equal("no connection to GitHub", HistoryText.ShortReason("Not done – no connection to GitHub"));
            Assert.Equal("the uninstaller is still running", HistoryText.ShortReason("Not confirmed – the uninstaller is still running"));
            Assert.Equal(
                "Nie wykonano – no network",
                HistoryText.Event("install-app", "Failed", "github: rustdesk/rustdesk", "Not done – no network"));
        }
    }

    [Fact]
    public void History_RebootDetectMessage_EnglishEntryInPolishRun()
    {
        using (L.Use(UiLanguage.Polish))
        {
            Assert.Equal("Po restarcie: zmiana aktywna", HistoryText.Event("detect", "Applied", "The change is active after the restart."));
            Assert.Equal("Po restarcie: zmiana aktywna", HistoryText.Event("detect", "Applied", "Zmiana aktywna po restarcie."));
        }
    }

    [Fact]
    public void ShortReason_PolishRun_Unchanged()
        => Assert.Equal("brak sieci", HistoryText.ShortReason("Nie wykonano – brak sieci"));

    [Fact]
    public void History_Event_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Apply started", HistoryText.Event("apply", "Started", null));
            Assert.Equal("Applied – takes effect after restart", HistoryText.Event("apply", "PendingReboot", null));
            Assert.Equal("Apply: Error – rollback incomplete", HistoryText.Event("apply", "FailedRollbackIncomplete", null));
            Assert.Equal("Undo: Undo incomplete – reason", HistoryText.Event("undo", "UndoIncomplete", "reason"));
            Assert.Equal("Removal not confirmed – reason", HistoryText.Event("remove-app", "NotConfirmed", "reason"));
            Assert.Equal("Installed and verified", HistoryText.Event("install-app", "Installed", null));
            Assert.Equal("Not done – no network", HistoryText.Event("install-app", "Failed", "github: rustdesk/rustdesk", "Not done – no network"));
        }
    }

    [Fact]
    public void History_RebootDetectMessage_HiddenInBothLanguages()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("After restart: change active", HistoryText.Event("detect", "Applied", "Zmiana aktywna po restarcie."));
            Assert.Equal("After restart: change active", HistoryText.Event("detect", "Applied", "The change is active after the restart."));
        }
    }

    [Fact]
    public void History_Texts_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Change history", HistoryText.PageTitle);
            Assert.Equal("Status", HistoryText.StateLabel);
            Assert.Equal("Go to: Apps", HistoryText.GoToAppsLink);
            Assert.Equal("All entries", HistoryText.FilterName(HistoryFilter.All));
            Assert.Equal("App install", HistoryText.KindLine(HistoryKind.AppInstall, null));
            Assert.Equal("item not in this catalog", HistoryText.KindLine(HistoryKind.Change, null));
            Assert.Equal("This change applies to account jan. To undo it, sign in to that account and run the program there.", HistoryText.UndoOtherAccount("jan"));
            Assert.Equal("Couldn't read the change history: broken", HistoryText.LoadFailed("broken"));
        }
    }

    [Fact]
    public void BatchRun_Summary_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var run = new BatchRun(Confirmation(GuiOperation.Apply, false, 2));
            Assert.Equal("Applying changes", run.Title);
            Assert.Equal("step 1 of 2", run.Subtitle);
            Assert.Equal("Waiting", run.Steps[0].StatusText);

            run.Complete(Report(Result("id1", TweakOutcome.Applied), Result("id2", TweakOutcome.Failed, "boom")));

            Assert.Equal("Finished", run.Title);
            Assert.Equal("1 of 2 applied", run.Subtitle);
            Assert.Equal("Applied and verified", run.Steps[0].StatusText);
            Assert.Equal("Error", run.Steps[1].StatusText);

            var undo = new BatchRun(Confirmation(GuiOperation.Undo, false, 1));
            undo.Complete(Report(Result("id1", TweakOutcome.Undone)));
            Assert.Equal("1 of 1 undone", undo.Subtitle);

            var remove = new BatchRun(Confirmation(GuiOperation.RemoveApps, false, 2));
            remove.Complete(Report(Result("id1", TweakOutcome.Removed)));
            Assert.Equal("1 of 2 removed", remove.Subtitle);
        }
    }

    [Fact]
    public void BatchRun_ResultText_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var run = new BatchRun(Confirmation(GuiOperation.Apply, true, 1));
            run.Complete(Report(Result("id1", TweakOutcome.FailedRollbackIncomplete, "boom", reboot: false, notRestored: new[] { "HKLM\\X" })));

            Assert.Equal(
                "Finished: 0 of 1 applied\r\nRestore point – Skipped\r\nItem 1 – Error\r\n  boom\r\n  Couldn't roll back everything:\r\n  HKLM\\X",
                run.ResultText());
        }
    }

    [Fact]
    public void BatchRun_RebootBanner_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var one = new BatchRun(Confirmation(GuiOperation.Apply, false, 1));
            one.Complete(Report(Result("id1", TweakOutcome.PendingReboot, reboot: true)));
            Assert.Equal("1 change takes effect only after the computer restarts.", one.RebootText);
            Assert.EndsWith("Restart required. 1 change takes effect only after the computer restarts.", one.ResultText(), StringComparison.Ordinal);

            Assert.Equal("2 changes take effect only after the computer restarts.", GuiText.RebootBannerText(2));
        }
    }

    [Fact]
    public void DriftBanner_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Applied settings have changed.", GuiText.DriftTitle);
            Assert.Equal("1 item is no longer fully applied.", GuiText.DriftBannerText(1));
            Assert.Equal("2 items are no longer fully applied.", GuiText.DriftBannerText(2));
            Assert.Equal("5 items are no longer fully applied.", GuiText.DriftBannerText(5));
        }
    }

    [Fact]
    public void BatchRun_InstallProgress_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var run = new BatchRun(Confirmation(GuiOperation.InstallApps, false, 2));
            Assert.Equal("Installing apps", run.Title);
            Assert.Equal("App 1 of 2 · Next: Item 2", run.Subtitle);

            run.OnStep(new BatchStepEvent(1, 2, BatchStepKind.Item, "id2", BatchStepPhase.Started, T0));
            Assert.Equal("App 2 of 2", run.Subtitle);
            Assert.Equal("In progress", run.Steps[1].StatusText);
        }
    }

    [Fact]
    public void SeriesConfirmation_Title_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var undo = Build(GuiOperation.Undo, true, true, null, TestTweaks.TwoValues("a"));
            Assert.Equal("Undo selected", undo.Title);
            Assert.Equal("1 item", undo.Subtitle);
            Assert.Equal("Undo (1)", undo.PrimaryText);
            Assert.Equal(new SeriesFact("Restore point", "No – undo doesn't create one"), undo.Facts[0]);

            var single = Build(GuiOperation.Apply, false, false, null, TestTweaks.TwoValues("a"));
            Assert.Equal("Apply", single.Title);
            Assert.Equal("Apply", single.PrimaryText);
        }
    }

    [Fact]
    public void SeriesConfirmation_ProtectionOff_English()
    {
        using (L.Use(UiLanguage.English))
        {
            SeriesFact Point(bool? protection) => SeriesConfirmationBuilder.Build(
                GuiOperation.Apply, new[] { TestTweaks.TwoValues("a") }, true, true, protection, null, _ => Array.Empty<PlannedChange>(), new ListLog()).Facts[0];

            Assert.Equal(
                new SeriesFact("Restore point", "Won't be created – System Protection is turned off")
                {
                    Hint = "You can turn it on in \"Repairs and tools\", item \"System Protection\".",
                },
                Point(false));
            Assert.Equal(new SeriesFact("Restore point", "Yes, if possible – couldn't check System Protection"), Point(null));

            var run = new BatchRun(Confirmation(GuiOperation.Apply, true, 1));
            run.Complete(new GuiOperationReport
            {
                TweakId = "seria",
                Operation = GuiOperation.Apply,
                Batch = new BatchResult { RestorePoint = new RestorePointResult(RestorePointStatus.ProtectionDisabled, "System Protection is turned off.", 1058) },
            });
            Assert.Equal(
                new[] { "System Protection is turned off. You can turn it on in \"Repairs and tools\", item \"System Protection\"." }, run.Steps[0].Details);
        }
    }

    [Fact]
    public void SeriesConfirmation_Facts_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var reboot = TestTweaks.TwoValues("a") with { RequiresReboot = true, Reversible = false, Title = "First" };
            var one = Build(GuiOperation.Apply, true, true, null, reboot, TestTweaks.TwoValues("b"));
            Assert.Equal(
                new[]
                {
                    new SeriesFact("Restore point", "The program will try to create one before the first change"),
                    new SeriesFact("Restart", "Required for 1 item"),
                    new SeriesFact("Undo", "Not possible for: First"),
                    new SeriesFact("Scope", "the whole computer only"),
                },
                one.Facts);
            Assert.Empty(one.Items[0].Notes);
            Assert.Equal(new[] { "Takes effect after a restart." }, Build(GuiOperation.Apply, false, true, null, reboot).Items[0].Notes);

            var two = Build(GuiOperation.Apply, true, false, null, reboot, reboot with { Id = "c" });
            Assert.Equal(new SeriesFact("Restart", "Required for 2 items"), two.Facts[1]);
            Assert.Equal(new SeriesFact("Restore point", "No – turned off in Settings"), two.Facts[0]);

            var none = Build(GuiOperation.Apply, true, true, null, TestTweaks.TwoValues("b"));
            Assert.Equal(new SeriesFact("Restart", "Not needed"), none.Facts[1]);
            Assert.Equal(new SeriesFact("Undo", "Possible for all items, from Change history"), none.Facts[2]);

            var action = Build(GuiOperation.Execute, false, true, null, TestTweaks.Action());
            Assert.Equal(new[] { new SeriesFact("Undo", "Not possible – actions can't be undone") }, action.Facts);

            string Value(string name, string? userName, params TweakDefinition[] tweaks)
                => Build(GuiOperation.Apply, true, true, userName, tweaks).Facts.Single(fact => fact.Name == name).Value;

            var machine = TestTweaks.TwoValues("m");
            var user = TestTweaks.UserMenuDelay();
            Assert.Equal("1 for account jan, 2 for the whole computer", Value("Scope", "jan", user, machine, machine));
            Assert.Equal("1 for the current account, 1 for the whole computer", Value("Scope", null, user, machine));
            Assert.Equal("account jan", Value("Scope", "jan", user));
            Assert.Equal("the current account", Value("Scope", null, user));

            Assert.Equal(
                new[] { "Applies to account jan.", "Applies to all accounts on this PC." },
                Build(GuiOperation.Apply, true, true, "jan", user, machine).Items.Select(item => Assert.Single(item.OwnFacts)));
            Assert.Equal(new[] { "Applies to the current account." }, Build(GuiOperation.Apply, true, true, null, user, machine).Items[0].OwnFacts);

            var explorer = machine with { EffectAfter = EffectAfter.ExplorerRestart };
            var signIn = machine with { EffectAfter = EffectAfter.SignIn };
            Assert.Equal("Not needed; 1 change shows after File Explorer restarts", Value("Restart", null, explorer));
            Assert.Equal(
                "Not needed; 2 changes show after File Explorer restarts; 1 change shows after you sign in again", Value("Restart", null, explorer, explorer, signIn));
            Assert.Equal("Not needed; 5 changes show after you sign in again", Value("Restart", null, signIn, signIn, signIn, signIn, signIn));

            var settings = machine with { OrganizationNotice = OrganizationNotice.Settings };
            var edge = machine with { OrganizationNotice = OrganizationNotice.Edge };
            Assert.Equal("a notice about management by your organization will appear (2 changes)", Value("Windows Settings", null, settings, settings, edge));
            Assert.Equal("treats the changed settings as managed by your organization and won't let you change them (1 change)", Value("Microsoft Edge", null, settings, edge));
        }
    }

    [Fact]
    public void SeriesConfirmation_Technical_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var change = new PlannedChange { Description = @"HKLM\X\A", Current = "0", Target = "1" };
            var apply = SeriesConfirmationBuilder.Build(
                GuiOperation.Apply, new[] { TestTweaks.TwoValues("a") }, false, true, true, null, _ => new[] { change }, new ListLog());
            Assert.Equal(new[] { new SeriesFact("Where", @"HKLM\X\A"), new SeriesFact("Change", "0 to 1") }, apply.Items[0].Technical);

            var log = new ListLog();
            var failed = SeriesConfirmationBuilder.Build(
                GuiOperation.Apply, new[] { TestTweaks.TwoValues("a") }, false, true, true, null, _ => throw new InvalidOperationException("boom"), log);
            Assert.Equal(new[] { new SeriesFact("Details", "unavailable: boom") }, failed.Items[0].Technical);
            Assert.Equal("WARN [Gui] Change preview for a unavailable: boom", Assert.Single(log.Lines));
        }
    }

    [Fact]
    public void LogLine_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var at = new DateTimeOffset(2026, 10, 28, 9, 5, 7, TimeSpan.Zero);
            var time = LogLineText.Time(at);
            Assert.Equal(time + " [Error] boom", LogLineText.ForClipboard(new GuiLogLine(at, GuiLogLevel.Error, "boom")));
            Assert.Equal(time + " [Warning] careful", LogLineText.ForClipboard(new GuiLogLine(at, GuiLogLevel.Warning, "careful")));
            Assert.Equal(time + " [Info] ok", LogLineText.ForClipboard(new GuiLogLine(at, GuiLogLevel.Info, "ok")));
            Assert.Equal("Access denied. Path copied.", LogLineText.RevealFailed("Access denied", true));
            Assert.Equal("1 error, 2 warnings", GuiText.LogSummary(1, 2));
            Assert.Equal("2 errors, 1 warning", GuiText.LogSummary(2, 1));
            Assert.Equal("0 errors, 22 warnings", GuiText.LogSummary(0, 22));
            Assert.Equal("1000 errors, 1001 warnings", GuiText.LogSummary(1000, 1001));
        }
    }

    [Fact]
    public void States_And_Outcomes_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Partially applied", GuiText.StateName(DetectionState.Partial));
            Assert.Equal("—", GuiText.StateName(null));
            Assert.Equal("Applied – restart required", GuiText.OutcomeName(TweakOutcome.PendingReboot));
            Assert.Equal("Installed (reported by winget)", GuiText.OutcomeName(TweakOutcome.InstalledUnverified));
            Assert.Equal("Risk: caution", GuiText.RiskToolTip(RiskLevel.Caution));
            Assert.Equal("Hide experimental", GuiText.RiskFilterName(RiskFilter.NoExperimental));
            Assert.Equal("Install", GuiText.OperationName(GuiOperation.InstallApps));
        }
    }

    [Fact]
    public void EditionsLine_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Works in editions: Pro.", GuiText.EditionsLine(new[] { EditionFamily.Pro }));
            Assert.Equal("Works in editions: Home and Pro.", GuiText.EditionsLine(new[] { EditionFamily.Pro, EditionFamily.Home }));
            Assert.Equal(
                "Works in editions: Home, Pro, Enterprise and Education.",
                GuiText.EditionsLine(new[] { EditionFamily.Home, EditionFamily.Pro, EditionFamily.Business }));
        }
    }

    [Fact]
    public void ItemRow_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Applied. Waiting for restart.", GuiText.ItemRowSubtitle("Applied", RebootPendingKind.Applied));
            Assert.Equal("Undone. Waiting for restart.", GuiText.ItemRowSubtitle("Applied", RebootPendingKind.Undone));
            Assert.Equal("Turn off Widgets, Not applied, Suggested", GuiText.ItemRowName("Turn off Widgets", "Not applied", suggested: true));
            Assert.Equal("Undo: item \"x.y\" isn't in the catalog – nothing was changed.", GuiText.ItemNotFound(GuiOperation.Undo, "x.y"));
        }
    }

    [Fact]
    public void Counters_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("1 of 1 setting applied", GuiText.CategoryCounterDescription(1, 1, 0, 0));
            Assert.Equal("0 of 13 settings applied", GuiText.CategoryCounterDescription(0, 13, 0, 0));
            Assert.Equal("1 panel", GuiText.CategoryCounterDescription(0, 0, 0, 1));
            Assert.Equal("2 panels", GuiText.CategoryCounterDescription(0, 0, 0, 2));
            Assert.Equal("1 action", GuiText.CategoryCounterDescription(0, 0, 1, 0));
            Assert.Equal("2 actions", GuiText.CategoryCounterDescription(0, 0, 2, 0));
            Assert.Equal("2 items", GuiText.CategoryCounterDescription(0, 0, 1, 1));
            Assert.Equal("1 app", GuiText.AppsCounterDescription(1));
            Assert.Equal("2 apps", GuiText.AppsCounterDescription(2));
            Assert.Equal("1 active change", GuiText.HistoryCounterDescription(1));
            Assert.Equal("2 active changes", GuiText.HistoryCounterDescription(2));
        }
    }

    [Fact]
    public void SelectionBar_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Select what you want to change.", GuiText.SelectionBarTitle(0, 0, 0));
            Assert.Equal("1 item selected", GuiText.SelectionBarTitle(1, 1, 0));
            Assert.Equal("2 items selected: 2 to undo", GuiText.SelectionBarTitle(2, 0, 2));
            Assert.Equal("3 items selected: 2 to apply, 1 to undo", GuiText.SelectionBarTitle(3, 2, 1));
            Assert.Equal(
                "1 requires a restart. The program will try to create a restore point before applying.",
                GuiText.SelectionBarDetails(1, true, true, true));
            Assert.Equal("2 require a restart. No restore point.", GuiText.SelectionBarDetails(2, true, false, true));
            Assert.Equal("A restore point won't be created – System Protection is turned off.", GuiText.SelectionBarDetails(0, true, true, false));
        }
    }

    [Fact]
    public void FilterAndSearch_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Hidden by the filter: 3", GuiText.FilterNote(3, 0));
            Assert.Equal("Applied items shown despite the filter: 2", GuiText.FilterNote(0, 2));
            Assert.Equal("Hidden by the filter: 3. Applied items shown despite the filter: 2", GuiText.FilterNote(3, 2));
            Assert.Equal("Nothing matches \"dns\".", GuiText.EmptySearchText(" dns ", 0));
            Assert.Equal("A filter hides the matching items.", GuiText.EmptySearchText("dns", 2));
            Assert.Equal("Search results", GuiText.SearchTitle);
            Assert.Equal("Show", GuiText.ShowLabel);
            Assert.Equal("Selected", GuiText.SelectedViewTitle);
            Assert.Equal("Show selected", GuiText.ShowSelectedLink);
            Assert.Equal("Nothing is selected.", GuiText.SelectedViewEmpty);
            Assert.Equal(
                new[] { "All", "Not applied", "Applied", "Selected" },
                new[] { ShowFilter.All, ShowFilter.NotApplied, ShowFilter.Applied, ShowFilter.Selected }.Select(GuiText.ShowFilterName));
        }
    }

    [Fact]
    public void CancelledBatch_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Batch canceled: Apply – 1 item (A).", GuiText.CancelledBatch(GuiOperation.Apply, new[] { "A" }));
            Assert.Equal(
                "Batch canceled: Undo – 4 items (A; B; C and 1 other).",
                GuiText.CancelledBatch(GuiOperation.Undo, new[] { "A", "B", "C", "D" }));
            Assert.Equal(
                "Batch canceled: Undo – 5 items (A; B; C and 2 others).",
                GuiText.CancelledBatch(GuiOperation.Undo, new[] { "A", "B", "C", "D", "E" }));
        }
    }

    [Fact]
    public void Links_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Address copied: https://x", GuiText.UrlCopied("https://x"));
            Assert.Equal(
                "Couldn't open the page: Blocked. Address copied: https://x",
                GuiText.OpenUrlFailed("Blocked.", "https://x", true));
            Assert.Equal("Couldn't open the page: Blocked. Couldn't copy the address either.", GuiText.OpenUrlFailed("Blocked.", "https://x", false));
        }
    }

    [Fact]
    public void ActionWindow_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Step 1 of 2", GuiText.ActionStepText(0, 2));
            Assert.Equal("Next: SFC", GuiText.ActionNextStageText("SFC"));
            Assert.Equal("Stop after this step", GuiText.ActionStopText);
            Assert.Equal("Don't turn off the computer while the operation is running.", GuiText.ActionProgressHint);

            var run = new ActionRun(new SeriesConfirmation(
                GuiOperation.Execute, "Run", "Repair", Array.Empty<SeriesFact>(), new[] { Item("r", "Repair") }, "Run", false));
            Assert.Equal("in progress", run.Subtitle);
            Assert.Equal("Preparing…", run.Stage);

            run.Complete(new GuiOperationReport
            {
                TweakId = "r",
                Operation = GuiOperation.Execute,
                Result = new TweakResult { TweakId = "r", Outcome = TweakOutcome.Executed, RequiresReboot = true, NotRestored = new[] { "X" } },
            });

            Assert.Equal(
                "Finished: Done\r\nRepair\r\n  Not restored: X\r\nRestart required. The full effect comes only after the computer restarts.",
                run.ResultText());

            var failed = new ActionRun(new SeriesConfirmation(
                GuiOperation.Execute, "Run", "Repair", Array.Empty<SeriesFact>(), new[] { Item("r", "Repair") }, "Run", false));
            failed.Complete(new GuiOperationReport { TweakId = "r", Operation = GuiOperation.Execute });
            Assert.Equal("Finished with an error", failed.Title);
            Assert.Equal(new[] { "The action returned no result." }, failed.ResultLines);
        }
    }

    [Fact]
    public void Session_Lines_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var f = new EngineFixture();
            var session = Session(f, TestTweaks.TwoValues("a"), TestTweaks.TwoValues("b"));

            var report = session.RunBatch(new[] { "a", "b" }, GuiOperation.Apply, confirmed: true);

            Assert.Contains(report.Lines, line => line.Text == "Batch: 2 of 2 succeeded.");
            Assert.Equal("DSOptimizer – before changes (2)", Assert.Single(f.RestorePoints.Descriptions));

            var refused = Session(new EngineFixture(), TestTweaks.TwoValues("a") with { Risk = RiskLevel.Caution })
                .Run("a", GuiOperation.Apply, confirmed: false);
            Assert.Equal("The operation requires confirmation – nothing was changed.", Assert.Single(refused.Lines).Text);
        }
    }

    [Fact]
    public void Session_StoppedLine_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var session = Session(new EngineFixture(), TestTweaks.TwoValues("t.one"), TestTweaks.TwoValues("t.two"));
            session.CreateRestorePoint = false;
            var stop = new BatchStop();
            var steps = new ListProgress<BatchStepEvent>
            {
                OnReport = step =>
                {
                    if (step.Kind == BatchStepKind.Item && step.TweakId == "t.one" && step.Phase == BatchStepPhase.Started)
                    {
                        stop.Request();
                    }
                },
            };

            var report = session.RunBatch(new[] { "t.one", "t.two" }, GuiOperation.Apply, confirmed: true, steps, stop);

            Assert.Contains(report.Lines, line => line.Level == GuiLogLevel.Warning && line.Text == "Dwie wartości: Skipped – stopped.");
            Assert.Contains(report.Lines, line => line.Text == "Batch: 1 of 2 succeeded.");
        }
    }

    [Fact]
    public void Session_FullResultInLogFile_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var f = new EngineFixture();
            f.Scripts.On("RUN", 0, "line 1", "line 2", "line 3");
            var session = Session(f, TestTweaks.Action());

            var report = session.Run("test.action", GuiOperation.Execute, confirmed: true);

            Assert.Contains(report.Lines, line => line.Text == "Akcja: Done – line 1 | line 2 | line 3 (full result in the log file)");
            Assert.Contains(
                f.Log.Lines,
                line => line.StartsWith("INFO [Gui] test.action: full result:" + Environment.NewLine, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Session_DetectAfterOperationFailed_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var f = new EngineFixture();
            f.Registry.Set(@"HKLM\SOFTWARE\DSO\Inna", "X", RegValue.FromDWord(1));
            var other = TestTweaks.TwoValues("t.other") with
            {
                Title = "Other item",
                Registry = new[]
                {
                    new RegistryEntry { Path = @"HKLM\SOFTWARE\DSO\Inna", Name = "X", Value = RegValue.FromDWord(1), Original = RegValue.FromDWord(0) },
                },
            };
            f.Scripts.On("RUN", _ =>
            {
                f.Journal.LoadException = new InvalidOperationException("journal broken");
                return FakeScriptRunner.Result(0);
            });
            var session = Session(f, TestTweaks.Action(), other);

            var report = session.Run("test.action", GuiOperation.Execute, confirmed: true);

            var error = Assert.Single(report.Lines, line => line.Level == GuiLogLevel.Error);
            Assert.Equal("Other item: couldn't check the status after the operation – journal broken", error.Text);
        }
    }

    [Fact]
    public void Session_UnexpectedError_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var f = new EngineFixture();
            var services = new EngineServices
            {
                Registry = f.Registry,
                Services = f.Services,
                Scripts = f.Scripts,
                Launcher = f.Launcher,
                Journal = f.Journal,
                RestorePoints = f.RestorePoints,
                SystemInfo = f.SystemInfo,
                User = f.User,
                Log = new ThrowingInfoLog(),
                Clock = f.Clock,
            };
            var session = new GuiSession(new LoadedCatalog(new[] { TestTweaks.Panel() }, "sha256:test"), services);

            var report = session.Run("test.panel", GuiOperation.Execute, confirmed: false);

            Assert.Equal("Panel: Error – Unexpected error: log broken", Assert.Single(report.Lines).Text);
            Assert.Equal("Unexpected error: log broken", report.Result!.Message);
        }
    }

    [Fact]
    public void Session_PendingRebootReadFailed_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var f = new EngineFixture();
            f.Journal.LoadException = new JournalStoreException("access denied");

            var status = Session(f, TestTweaks.TwoValues("a")).PendingReboot(T0, T0);

            Assert.Equal("Couldn't check whether a restart is pending: access denied", status.Warning);
        }
    }

    private sealed class ThrowingInfoLog : Core.Abstractions.ILog
    {
        public void Info(string component, string message) => throw new InvalidOperationException("log broken");

        public void Warn(string component, string message)
        {
        }

        public void Fail(string component, string message, Exception? exception = null)
        {
        }
    }

    [Fact]
    public void Specification_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var log = new ListLog();
            SpecificationText.LogSaveResult(log, @"E:\x.txt", true, null);
            SpecificationText.LogSaveResult(log, @"E:\y.txt", false, "not ready");
            SpecificationText.LogCopied(log);

            Assert.Equal(
                new[]
                {
                    @"INFO [Specification] Report saved: E:\x.txt",
                    @"WARN [Specification] Couldn't save the report to E:\y.txt: not ready",
                    "INFO [Specification] Specification copied to the clipboard.",
                },
                log.Lines);
            Assert.Equal("Couldn't copy the specification to the clipboard: busy", SpecificationText.CopyFailedMessage("busy"));
        }
    }

    [Fact]
    public void ClipboardRecovered_English()
    {
        using (L.Use(UiLanguage.English))
        {
            COMException error = new("locked", unchecked((int)0x800401D0));
            Assert.Equal(
                "The clipboard reported error 0x800401D0 (locked), but the text is on the clipboard – treated as copied.",
                ClipboardCopy.RecoveredMessage(error));
        }
    }

    [Fact]
    public void FixedTexts_English()
    {
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Restart required.", GuiText.RebootTitle);
            Assert.Equal("The computer will restart. Save your work in open programs.", GuiText.RestartConfirmText);
            Assert.Equal("Search all categories", GuiText.SearchPlaceholder);
            Assert.Equal("Suggested. The program doesn't select this on its own: use \"Select suggested\" or select the item yourself.", GuiText.SuggestedTooltip);
            Assert.Equal("Further window errors go only to the log file (more than 5 within 10 s).", GuiText.WindowErrorsMuted);
        }
    }
}
