using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Principal;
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
/// Pasek serii w czasie „Odśwież”: liczniki stoją na ostatnim znanym stanie, przyciski są nieaktywne do końca odczytu, a seria bierze
/// pozycje według świeżego stanu. Katalog testu czyta wyłącznie <see cref="RegistrySandbox"/>, a okno serii to atrapa, która anuluje.
/// </summary>
[Trait("Category", "Windows")]
public class SelectionBarRefreshTests
{
    private const string First = "test.first";
    private const string Second = "test.second";
    private const string Third = "test.third";

    [Fact]
    public void Refresh_KeepsCounts_BlocksSeries_ThenSeriesUsesFreshStates() => Run((vm, dialogs) =>
    {
        // Program pamięta: 1 i 2 niezastosowane, 3 zastosowana. W rejestrze jest już odwrotnie dla 1 i 3.
        Select(vm, First, DetectionState.NotApplied);
        Select(vm, Second, DetectionState.NotApplied);
        Select(vm, Third, DetectionState.Applied);
        var before = Bar(vm);
        Assert.Equal((2, 1), (vm.ApplicableCount, vm.UndoableCount));
        Assert.True(vm.ApplySelectedCommand.CanExecute(null));
        Assert.True(vm.UndoSelectedCommand.CanExecute(null));

        // Kolejka dispatchera stoi, więc odczyt trwa, dopóki test na niego nie zaczeka.
        var refresh = vm.RefreshCommand.ExecuteAsync(null);

        Assert.All(new[] { First, Second, Third }, id => Assert.Null(Item(vm, id).State));
        Assert.Equal(before, Bar(vm));
        AssertBlocked(vm, dialogs);

        // Część stanów już przyszła: licznik idzie za nimi, przyciski nadal czekają na koniec odczytu.
        Item(vm, First).SetState(DetectionState.Applied);
        Assert.Equal((1, 2), (vm.ApplicableCount, vm.UndoableCount));
        AssertBlocked(vm, dialogs);

        MainViewModelTests.Wait(refresh);

        Assert.False(vm.IsBusy);
        Assert.Equal((2, 1), (vm.ApplicableCount, vm.UndoableCount));
        MainViewModelTests.Wait(vm.ApplySelectedCommand.ExecuteAsync(null));
        Assert.Equal(new[] { Second, Third }, Assert.Single(dialogs.Series).Items.Select(item => item.Id));
    });

    [Fact]
    public void FirstCheck_NothingKnown_NothingToRun() => Run((vm, dialogs) =>
    {
        Item(vm, First).IsSelected = true;

        var refresh = vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal((0, 0), (vm.ApplicableCount, vm.UndoableCount));
        AssertBlocked(vm, dialogs);
        MainViewModelTests.Wait(refresh);
        Assert.Equal((0, 1), (vm.ApplicableCount, vm.UndoableCount));
    });

    /// <summary>Przyciski są nieaktywne, a wywołanie komendy z pominięciem przycisku też niczego nie otwiera.</summary>
    private static void AssertBlocked(MainViewModel vm, CancellingDialogs dialogs)
    {
        Assert.True(vm.IsBusy);
        Assert.False(vm.ApplySelectedCommand.CanExecute(null));
        Assert.False(vm.UndoSelectedCommand.CanExecute(null));
        Assert.True(vm.ApplySelectedCommand.ExecuteAsync(null).IsCompleted);
        Assert.True(vm.UndoSelectedCommand.ExecuteAsync(null).IsCompleted);
        Assert.Empty(dialogs.Series);
        Assert.Equal(0, dialogs.Confirms);
    }

    private static (string Title, string Details, string Apply, string Undo) Bar(MainViewModel vm)
        => (vm.SelectionBarTitle, vm.SelectionBarDetails, vm.ApplySelectedText, vm.UndoSelectedText);

    private static void Select(MainViewModel vm, string id, DetectionState state)
    {
        Item(vm, id).SetState(state);
        Item(vm, id).IsSelected = true;
    }

    private static ItemViewModel Item(MainViewModel vm, string id) => vm.Categories.SelectMany(category => category.Items).Single(item => item.Id == id);

    private static void Run(Action<MainViewModel, CancellingDialogs> body) => MainViewModelTests.RunOnSta(() =>
    {
        using var temp = new TempDirectory();
        using var sandbox = new RegistrySandbox();
        using (var key = sandbox.OpenOrCreate())
        {
            key.SetValue(First, 1);
        }

        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var path = sandbox.HkuPath(WindowsIdentity.GetCurrent().User!.Value);
        var definitions = new[] { First, Second, Third }.Select(id => new TweakDefinition
        {
            Id = id,
            Category = "ux",
            Kind = TweakKind.Tweak,
            Title = id,
            Risk = RiskLevel.Safe,
            Scope = TweakScope.Machine,
            Registry = new[] { new RegistryEntry { Path = path, Name = id, Value = RegValue.FromDWord(1), Original = RegValue.Absent } },
        }).ToList();
        var dialogs = new CancellingDialogs();
        body(MainViewModelTests.Create(temp, seriesDialogs: dialogs, catalog: new LoadedCatalog(definitions, "sha256:test")), dialogs);
    });

    /// <summary>Zapisuje, o co program pyta, i zawsze anuluje, więc nic się nie wykonuje.</summary>
    private sealed class CancellingDialogs : ISeriesDialogs
    {
        public List<SeriesConfirmation> Series { get; } = new();

        public int Confirms { get; private set; }

        public Task<bool> ConfirmAsync(SeriesConfirmation confirmation)
        {
            Confirms++;
            return Task.FromResult(false);
        }

        public Task<SeriesDialogResult> RunSeriesAsync(
            SeriesConfirmation confirmation, Func<IProgress<BatchStepEvent>, BatchStop, Task<GuiOperationReport>> run, bool offerExplorerRestart = false)
        {
            Series.Add(confirmation);
            return Task.FromResult(new SeriesDialogResult(null, false));
        }

        public Task<SeriesDialogResult> RunActionAsync(SeriesConfirmation confirmation, Func<IProgress<ActionProgress>, CancellationToken, Task<GuiOperationReport>> run)
            => throw new NotSupportedException();

        public Task<bool> ConfirmRestartAsync() => throw new NotSupportedException();

        public Task<bool> ConfirmContinueWithoutRestorePointAsync(string reason) => throw new NotSupportedException();
    }
}
