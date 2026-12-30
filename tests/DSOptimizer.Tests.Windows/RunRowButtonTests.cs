using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;
using DSOptimizer.App;
using DSOptimizer.App.Gui;
using DSOptimizer.App.ViewModels;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Windows.Support;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>
/// ▶ w wierszu naprawy i panelu jako przycisk: jedno kliknięcie i podwójne kliknięcie uruchamiają pozycję dokładnie raz, po tym samym
/// potwierdzeniu co „Uruchom”. Przycisk jest wycięty z MainWindow.xaml; katalog testu ma jedną akcję, która jest skryptem-markerem
/// dla <see cref="RecordingScriptRunner"/>, więc nic nie startuje.
/// </summary>
[Trait("Category", "Windows")]
public class RunRowButtonTests
{
    private const string Marker = "DSO-TEST-RUN-ROW";

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Fact]
    public void ItemRow_RunIconIsNamedButton()
    {
        var button = RunIconElement(LoadWindow());

        Assert.Equal("Button", button.Name.LocalName);
        Assert.Equal("{StaticResource RunRowButton}", (string?)button.Attribute("Style"));
        Assert.Equal("{Binding ExecuteCommand}", (string?)button.Attribute("Command"));
        Assert.Equal("{Binding RunButtonName}", (string?)button.Attribute("AutomationProperties.Name"));
        Assert.Equal("False", (string?)button.Attribute("Focusable"));
        Assert.StartsWith("{Binding IsExecutable,", (string?)button.Attribute("Visibility"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Click_RunsOnce(int clicks) => Run(confirm: true, (vm, list, scripts, dialogs) =>
    {
        list.SelectedItem = null;

        Click(list, vm, clicks);

        Assert.Equal(new[] { Marker }, scripts.Calls);
        Assert.Equal(1, dialogs.Confirms);
        Assert.Same(Item(vm), list.SelectedItem);
    });

    /// <summary>Szybka akcja może się skończyć przed drugim kliknięciem: przycisk jest wtedy znowu aktywny, a drugi klik ma nadal nic nie robić.</summary>
    [Fact]
    public void SecondClickOfDoubleClick_AfterFinishedRun_DoesNotRunAgain() => Run(confirm: true, (vm, list, scripts, _) =>
    {
        Click(list, vm, 1);
        MainViewModelTests.PumpUntil(() => !vm.IsBusy, "koniec akcji");
        Assert.True(Item(vm).ExecuteCommand.CanExecute(null));

        Assert.True(MainWindow.PressRunIcon(list, Row(list), clickCount: 2));
        Assert.True(MainWindow.PressRunIcon(list, Row(list), clickCount: 3));
        Assert.False(MainWindow.PressRunIcon(list, Row(list), clickCount: 1));
        Assert.Single(scripts.Calls);
    });

    [Fact]
    public void Click_DeclinedConfirmation_RunsNothing() => Run(confirm: false, (vm, list, scripts, dialogs) =>
    {
        Click(list, vm, 1);

        Assert.Equal(1, dialogs.Confirms);
        Assert.Empty(scripts.Calls);
    });

    [Fact]
    public void Busy_ButtonDisabled() => Run(confirm: true, (vm, list, _, _) =>
    {
        var button = RunButton(list);
        Assert.True(button.IsEnabled);

        typeof(MainViewModel).GetProperty(nameof(MainViewModel.IsBusy))!.GetSetMethod(nonPublic: true)!.Invoke(vm, new object[] { true });
        Pump();

        Assert.False(button.IsEnabled);
    });

    [Fact]
    public void AutomationName_SaysWhatRuns() => Run(confirm: true, (vm, list, _, _) =>
    {
        Assert.Equal("Uruchom: Akcja testu", Item(vm).RunButtonName);
        Assert.Equal("Uruchom: Akcja testu", new ButtonAutomationPeer(RunButton(list)).GetName());
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Run: Akcja testu", Item(vm).RunButtonName);
        }
    });

    /// <summary>
    /// Kliknięcia jak w oknie: wciśnięcie przechodzi najpierw przez <see cref="MainWindow.PressRunIcon"/>, a do przycisku dochodzi tylko, gdy
    /// okno go nie pochłonęło i przycisk jest aktywny. Prawdziwej myszy test nie rusza.
    /// </summary>
    private static void Click(ListBox list, MainViewModel vm, int clicks)
    {
        for (var count = 1; count <= clicks; count++)
        {
            var button = RunButton(list);
            if (!MainWindow.PressRunIcon(list, Row(list), count) && button.IsEnabled)
            {
                ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();
            }

            Pump();
        }

        MainViewModelTests.PumpUntil(() => !vm.IsBusy && !Item(vm).ExecuteCommand.IsRunning, "koniec akcji");
        Pump();
    }

    private static void Run(bool confirm, Action<MainViewModel, ListBox, RecordingScriptRunner, FakeDialogs> body) => MainViewModelTests.RunOnSta(() =>
    {
        using var temp = new TempDirectory();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var action = new TweakDefinition
        {
            Id = "tools.test-action",
            Category = "tools",
            Kind = TweakKind.Action,
            Title = "Akcja testu",
            Risk = RiskLevel.Safe,
            Scope = TweakScope.Machine,
            Script = new ScriptSet { Apply = Marker },
        };
        var scripts = new RecordingScriptRunner(Marker);
        var dialogs = new FakeDialogs(confirm);
        var vm = MainViewModelTests.Create(temp, seriesDialogs: dialogs, catalog: new LoadedCatalog(new[] { action }, "sha256:test"), scripts: scripts);
        body(vm, LoadList(vm), scripts, dialogs);
    });

    private static ItemViewModel Item(MainViewModel vm) => vm.Categories.SelectMany(category => category.Items).Single();

    private static ListBoxItem Row(ListBox list) => (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);

    private static Button RunButton(ListBox list) => Assert.Single(Buttons(Row(list)));

    private static IEnumerable<Button> Buttons(DependencyObject parent)
        => Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(parent))
            .Select(i => VisualTreeHelper.GetChild(parent, i))
            .SelectMany(child => child is Button button ? new[] { button } : Buttons(child));

    /// <summary>Lista z jedną pozycją, której wiersz to przycisk ▶ z MainWindow.xaml ze stylem z Tokens.xaml.</summary>
    private static ListBox LoadList(MainViewModel vm)
    {
        var window = LoadWindow();
        XNamespace ui = window.GetDefaultNamespace();
        var tokens = (ResourceDictionary)Application.LoadComponent(new Uri("/DSOptimizer;component/Themes/Tokens.xaml", UriKind.Relative));
        var template = new XElement(
            ui + "DataTemplate",
            window.Attributes().Where(attribute => attribute.IsNamespaceDeclaration),
            new XElement(
                ui + "Grid",
                new XElement(
                    ui + "Grid.Resources",
                    new XElement(
                        ui + "ResourceDictionary",
                        new XElement(
                            ui + "ResourceDictionary.MergedDictionaries",
                            new XElement(ui + "ResourceDictionary", new XAttribute("Source", "pack://application:,,,/DSOptimizer;component/Themes/Tokens.xaml"))),
                        new XElement(ui + "BooleanToVisibilityConverter", new XAttribute(X + "Key", "BoolToVisibility")))),
                RunIconElement(window)));
        var xaml = template.ToString();
        foreach (var space in new[] { "Gui", "ViewModels", "Views" })
        {
            xaml = xaml.Replace($"clr-namespace:DSOptimizer.App.{space}\"", $"clr-namespace:DSOptimizer.App.{space};assembly=DSOptimizer\"");
        }

        var list = new ListBox { Style = (Style)tokens["ItemListBox"], ItemTemplate = (DataTemplate)XamlReader.Parse(xaml), ItemsSource = new[] { Item(vm) } };
        list.Measure(new Size(400, 200));
        list.Arrange(new Rect(0, 0, 400, 200));
        list.UpdateLayout();
        Pump();
        return list;
    }

    private static XElement RunIconElement(XElement window)
        => window.Descendants().Single(element => element.Name.LocalName == "DataTemplate" && (string?)element.Attribute(X + "Key") == "ItemRowTemplate")
            .Descendants().Single(element => (string?)element.Attribute(X + "Name") == "RunIcon");

    private static XElement LoadWindow()
    {
        var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "DSOptimizer.sln")))
        {
            directory = directory.Parent;
        }

        return XDocument.Load(Path.Combine(directory.FullName, "src", "DSOptimizer.App", "MainWindow.xaml")).Root!;
    }

    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);

    private sealed class FakeDialogs(bool confirm) : ISeriesDialogs
    {
        public int Confirms { get; private set; }

        public Task<bool> ConfirmAsync(SeriesConfirmation confirmation)
        {
            Confirms++;
            return Task.FromResult(confirm);
        }

        public Task<SeriesDialogResult> RunSeriesAsync(
            SeriesConfirmation confirmation, Func<IProgress<BatchStepEvent>, BatchStop, Task<GuiOperationReport>> run, bool offerExplorerRestart = false)
            => throw new NotSupportedException();

        public Task<SeriesDialogResult> RunActionAsync(SeriesConfirmation confirmation, Func<IProgress<ActionProgress>, CancellationToken, Task<GuiOperationReport>> run)
            => throw new NotSupportedException();

        public Task<bool> ConfirmRestartAsync() => throw new NotSupportedException();

        public Task<bool> ConfirmContinueWithoutRestorePointAsync(string reason) => throw new NotSupportedException();
    }
}
