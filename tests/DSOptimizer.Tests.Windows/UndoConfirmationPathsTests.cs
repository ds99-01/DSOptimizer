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
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Windows.Support;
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
