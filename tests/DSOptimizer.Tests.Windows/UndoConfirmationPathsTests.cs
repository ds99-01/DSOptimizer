using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using DSOptimizer.App.Gui;
using DSOptimizer.App.ViewModels;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Journal;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Windows.Support;
using DSOptimizer.Windows;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>
/// Każda droga cofania w oknie (seria, jedna zaznaczona pozycja, „Cofnij” z Historii zmian) pyta i pokazuje te same ostrzeżenia: tylko te o cofaniu.
/// Okno to atrapa, która zapisuje pytanie i anuluje, więc nic się nie wykonuje.
/// </summary>
[Trait("Category", "Windows")]
public class UndoConfirmationPathsTests
{
    private const string Marked = "test.marked";
    private const string Plain = "test.plain";

    [Fact]
    public void Series_OneSelected_AndHistory_ShowOnlyUndoWarnings() => MainViewModelTests.RunOnSta(() =>
    {
        using var temp = new TempDirectory();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var dialogs = new CancellingDialogs();
        var vm = MainViewModelTests.Create(temp, seriesDialogs: dialogs, catalog: new LoadedCatalog(new[] { Tweak(Marked) with { UndoWarnings = new[] { 2 } }, Tweak(Plain) }, "sha256:test"));

        Select(vm, Marked);
        MainViewModelTests.Wait(vm.UndoSelectedCommand.ExecuteAsync(null));
        MainViewModelTests.Wait(vm.UndoFromHistoryAsync(Entry(Marked)));
        Select(vm, Plain);
        MainViewModelTests.Wait(vm.UndoSelectedCommand.ExecuteAsync(null));

        Assert.Equal(3, dialogs.Asked.Count);
        Assert.All(dialogs.Asked, window =>
        {
            Assert.Equal(GuiOperation.Undo, window.Operation);
            var item = window.Items.Single(shown => shown.Id == Marked);
            Assert.Equal(new[] { "Szkoda cofnięcia." }, item.Warnings);
            Assert.Empty(item.Summary);
            Assert.Empty(item.Notes);
        });
        var others = dialogs.Asked[2].Items.Single(item => item.Id == Plain);
        Assert.False(others.ReadFirst);
        Assert.Empty(others.Warnings);
    });

    /// <summary>
    /// Wycofanej pozycji nie ma na liście, a „Cofnij” z Historii zmian i tak otwiera jedno okno z jej tytułem. RISK: jej definicja wskazuje prawdziwe
    /// HKLM tego komputera, więc okno tylko anuluje, a test nigdy nie potwierdza cofnięcia (cofanie sprawdzają testy Unit na atrapie rejestru).
    /// </summary>
    [Fact]
    public void History_RetiredItem_AsksOnce_CancelChangesNothing() => MainViewModelTests.RunOnSta(() =>
    {
        // Bez wymuszonego potwierdzenia „Cofnij” ruszyłoby od razu na prawdziwym rejestrze: wtedy test kończy się tutaj.
        var retired = RetiredTweaks.Find("ux.game-dvr-policy");
        Assert.True(retired is not null && GuiRules.RequiresConfirmation(retired, GuiOperation.Undo), "Wycofana pozycja musi wymagać potwierdzenia cofnięcia.");

        using var temp = new TempDirectory();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        SeedRetired(temp);
        var before = JournalText(temp);
        var dialogs = new CancellingDialogs();
        var vm = MainViewModelTests.Create(temp, seriesDialogs: dialogs, catalog: new LoadedCatalog(new[] { Tweak(Plain) }, "sha256:test"));
        _ = vm.History.RefreshAsync();
        MainViewModelTests.PumpUntil(() => !vm.History.IsLoading && vm.History.Entries.Count == 1, "wczytanie historii");
        var entry = vm.History.Entries.Single().Entry;
        Assert.Null(entry.UndoBlockedReason);

        MainViewModelTests.Wait(vm.UndoFromHistoryAsync(entry));
        MainViewModelTests.PumpUntil(() => vm.LogLines.Count > 0, "linia dziennika");

        var window = Assert.Single(dialogs.Asked);
        Assert.Equal(GuiOperation.Undo, window.Operation);
        Assert.Equal(retired!.Title, Assert.Single(window.Items).Title);
        var line = Assert.Single(vm.LogLines);
        Assert.Equal((GuiLogLevel.Info, MainViewModel.CanceledText(GuiOperation.Undo, retired.Title)), (line.Level, line.Text));
        Assert.False(vm.IsBusy);
        Assert.Equal(before, JournalText(temp));
        Assert.DoesNotContain(vm.Categories.SelectMany(category => category.Items), item => item.Id == retired.Id);
    });

    private static IJournalStore Journal(TempDirectory temp) => AppComposition.Create(temp.AppRoot, null).Services.Journal;

    private static string JournalText(TempDirectory temp) => JournalSerializer.Serialize(Journal(temp).Load().Document);

    /// <summary>Wpis celowo nie ma rekordów (<c>Baseline</c>): gdyby cofnięcie na tym komputerze przypadkiem ruszyło, nie miałoby czego zapisać w rejestrze.</summary>
    private static void SeedRetired(TempDirectory temp)
    {
        var journal = Journal(temp);
        var document = journal.Load().Document;
        var entry = new JournalEntry
        {
            EntryId = Guid.NewGuid(),
            TweakId = "ux.game-dvr-policy",
            UserSid = "S-1-5-21-1000",
            Status = JournalEntryStatus.Active,
            AppliedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
        };
        entry.Events.Add(new JournalEvent { At = entry.AppliedAt, Action = "apply", Outcome = nameof(TweakOutcome.Applied) });
        document.Entries.Add(entry);
        journal.Save(document);
    }

    private static void Select(MainViewModel vm, string id)
    {
        var item = vm.Categories.SelectMany(category => category.Items).Single(shown => shown.Id == id);
        item.SetState(DetectionState.Applied);
        item.IsSelected = true;
    }

    private static HistoryEntry Entry(string id)
        => new(Guid.NewGuid(), id, id, true, null, DateTimeOffset.UtcNow, "", HistoryState.Active, Array.Empty<HistoryEvent>(), true, null);

    /// <summary>Ryzyko „bezpieczne” i bez sugestii: przed poprawką pojedyncze cofnięcie nie pytało wcale.</summary>
    private static TweakDefinition Tweak(string id) => new()
    {
        Id = id,
        Category = "ux",
        Kind = TweakKind.Tweak,
        Title = id,
        Summary = "Opis zastosowania.",
        Risk = RiskLevel.Safe,
        Scope = TweakScope.Machine,
        Warnings = new[] { "Szkoda zastosowania.", "Szkoda cofnięcia." },
        Notes = new[] { "Uwaga." },
    };

    private sealed class CancellingDialogs : ISeriesDialogs
    {
        public List<SeriesConfirmation> Asked { get; } = new();

        public Task<bool> ConfirmAsync(SeriesConfirmation confirmation)
        {
            Asked.Add(confirmation);
            return Task.FromResult(false);
        }

        public Task<SeriesDialogResult> RunSeriesAsync(
            SeriesConfirmation confirmation, Func<IProgress<BatchStepEvent>, BatchStop, Task<GuiOperationReport>> run, bool offerExplorerRestart = false)
        {
            Asked.Add(confirmation);
            return Task.FromResult(new SeriesDialogResult(null, false));
        }

        public Task<SeriesDialogResult> RunActionAsync(SeriesConfirmation confirmation, Func<IProgress<ActionProgress>, CancellationToken, Task<GuiOperationReport>> run)
            => throw new NotSupportedException();

        public Task<bool> ConfirmRestartAsync() => throw new NotSupportedException();

        public Task<bool> ConfirmContinueWithoutRestorePointAsync(string reason) => throw new NotSupportedException();
    }
}
