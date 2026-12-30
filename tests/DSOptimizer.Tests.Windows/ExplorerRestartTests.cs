using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Xml.Linq;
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
/// „Uruchom ponownie Eksplorator” w wyniku serii i w banerze. Żaden test nie restartuje Eksploratora: okno serii i baner to same modele
/// z atrapami, a testy na <see cref="MainViewModel"/> mają własny katalog, w którym akcja <c>tools.restart-explorer</c> to skrypt-marker
/// dla <see cref="RecordingScriptRunner"/>, a ustawienia zapisują wyłącznie w <see cref="RegistrySandbox"/>.
/// </summary>
[Trait("Category", "Windows")]
public class ExplorerRestartTests
{
    private const string Marker = "DSO-TEST-RESTART-EXPLORER";
    private const string First = "test.explorer";
    private const string Second = "test.second";
    private const string Third = "test.third";

    private static TweakResult Item(string id, EffectAfter? effect = EffectAfter.ExplorerRestart, TweakOutcome outcome = TweakOutcome.Applied, bool reboot = false)
        => new() { TweakId = id, Outcome = outcome, EffectAfter = effect, RequiresReboot = reboot };

    // ---- Okno serii -------------------------------------------------------------------------------------------------------------

    private static SeriesWindowViewModel Finished(bool offer, params TweakResult[] results)
    {
        var confirmation = new SeriesConfirmation(
            GuiOperation.Apply,
            "Zastosuj",
            string.Empty,
            Array.Empty<SeriesFact>(),
            results.Select(result => new SeriesItem(result.TweakId, result.TweakId, RiskLevel.Safe, "", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<SeriesFact>())).ToList(),
            "Zastosuj",
            false);
        var report = new GuiOperationReport { TweakId = "seria", Operation = GuiOperation.Apply, Batch = new BatchResult { Results = results } };
        var vm = new SeriesWindowViewModel(
            confirmation, (_, _) => Task.FromResult(report), _ => { }, () => Task.FromResult(false), new FixedClock(), offer);
        var confirming = vm.PrimaryCommand.ExecuteAsync(null);
        Assert.True(confirming.IsCompleted);
        Assert.True(vm.IsResult);
        return vm;
    }

    [Fact]
    public void Result_WithExplorerItem_ShowsPrimaryButtonAndText()
    {
        var vm = Finished(offer: true, Item("a.b"), Item("a.c"), Item("a.d", effect: null));

        Assert.Equal(GuiText.ExplorerRestartTitle(2), vm.ExplorerTitle);
        Assert.Equal(GuiText.ExplorerRestartText, vm.ExplorerText);
        Assert.True(vm.HasExplorer);
        Assert.False(vm.HasResultNotes);
        Assert.True(vm.ShowExplorerRestartButton);
        Assert.True(vm.RestartExplorerCommand.CanExecute(null));
        Assert.False(vm.HasSignIn);
        Assert.False(vm.ShowRestartButton);
    }

    [Fact]
    public void Result_WithReboot_HidesExplorerButton()
    {
        var vm = Finished(offer: true, Item("a.b"), Item("a.c", effect: null, outcome: TweakOutcome.PendingReboot, reboot: true));

        Assert.True(vm.ShowRestartButton);
        Assert.False(vm.ShowExplorerRestartButton);
        Assert.False(vm.HasExplorer);
        Assert.Null(vm.ExplorerTitle);
        vm.RestartExplorerCommand.Execute(null);
        Assert.False(vm.ExplorerRestartRequested);
    }

    [Fact]
    public void Result_NotOffered_NoButton()
    {
        var vm = Finished(offer: false, Item("a.b"));

        Assert.True(vm.HasExplorer);
        Assert.False(vm.ShowExplorerRestartButton);
        Assert.False(vm.RestartExplorerCommand.CanExecute(null));
    }

    [Fact]
    public void Result_SignInItem_TextWithoutButton()
    {
        var vm = Finished(offer: true, Item("a.b", EffectAfter.SignIn));

        Assert.Equal(GuiText.SignInText(1), vm.SignInText);
        Assert.True(vm.HasSignIn);
        Assert.True(vm.HasResultNotes);
        Assert.False(vm.ShowExplorerRestartButton);
    }

    [Fact]
    public void RestartExplorerCommand_ClosesWindowAndSetsFlag()
    {
        var vm = Finished(offer: true, Item("a.b"));
        var closed = 0;
        vm.CloseRequested += (_, _) => closed++;

        vm.RestartExplorerCommand.Execute(null);

        Assert.True(vm.ExplorerRestartRequested);
        Assert.False(vm.RestartRequested);
        Assert.Equal(1, closed);
    }

    /// <summary>
    /// Prawdziwa stopka wyniku z SeriesWindow.xaml ze stylami z Tokens.xaml, przy szerokości okna (560 DIP = 600 bez marginesów): przyciski
    /// mieszczą się w wierszu, główny jest dokładnie jeden, a ostrzeżenie leży nad nimi w całości.
    /// </summary>
    [Theory]
    [InlineData(UiLanguage.Polish, true)]
    [InlineData(UiLanguage.English, true)]
    [InlineData(UiLanguage.Polish, false)]
    public void ResultFooter_FitsWindow_WarningAboveOnePrimaryButton(UiLanguage language, bool withExplorer)
    {
        MainViewModelTests.RunOnSta(() =>
        {
            using var scope = L.Use(language);
            var vm = Finished(offer: true, Enumerable.Range(1, 15).Select(i => Item("a.b" + i, withExplorer ? EffectAfter.ExplorerRestart : null)).ToArray());
            var footer = LoadPart("Views/SeriesWindow.xaml", "ResultFooter", vm);

            var buttons = Descendants(footer).OfType<Button>().Where(button => button.Visibility == Visibility.Visible).ToList();
            string[] Styled(string key) => buttons.Where(button => HasStyle(button, (Style)footer.FindResource(key))).Select(button => (string)button.Content).ToArray();
            var close = L.T("Zamknij");
            Assert.Equal(withExplorer ? new[] { GuiText.ExplorerRestartButton } : new[] { close }, Styled("PrimaryButton"));
            Assert.Equal(withExplorer ? new[] { close } : Array.Empty<string>(), Styled("SecondaryButton"));
            var row = (FrameworkElement)footer.FindName("ResultButtons");
            row.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Assert.InRange(row.DesiredSize.Width, 100, 560);

            Layout(footer, 560);
            var warning = Descendants(footer).OfType<TextBlock>().Where(block => block.IsVisible || block.ActualHeight > 0).SingleOrDefault(block => block.Text == GuiText.ExplorerRestartText);
            if (!withExplorer)
            {
                Assert.Null(warning);
                return;
            }

            Assert.NotNull(warning);
            Assert.Equal(TextTrimming.None, warning!.TextTrimming);
            Assert.Null(LayoutInformation.GetLayoutClip(warning));
            Assert.True(warning.ActualHeight > 0);
            Assert.Single(Descendants(footer).OfType<TextBlock>(), block => block.Text == GuiText.ExplorerRestartTitle(15));
            var restart = buttons.Single(button => (string)button.Content == GuiText.ExplorerRestartButton);
            Assert.True(warning.TranslatePoint(new Point(0, warning.ActualHeight), footer).Y <= restart.TranslatePoint(default, footer).Y);
            Assert.True(restart.TranslatePoint(new Point(restart.ActualWidth, restart.ActualHeight), footer).Y <= footer.DesiredSize.Height);
            Assert.Equal(GuiText.ExplorerRestartText, AutomationProperties.GetHelpText(restart));
        });
    }

    /// <summary>
    /// Kliknięcie przycisku jest zgodą, więc ostrzeżenie jest w stałej stopce razem z nim, a w przewijanej treści go nie ma (w długiej serii
    /// zostałoby poza widokiem).
    /// </summary>
    [Fact]
    public void ExplorerWarning_IsInFixedFooterOnly()
    {
        var window = LoadXaml("Views/SeriesWindow.xaml");
        var texts = window.Descendants().Where(element => (string?)element.Attribute("Text") == "{Binding ExplorerText}").ToList();

        var text = Assert.Single(texts);
        Assert.Contains(text.Ancestors(), element => (string?)element.Attribute(X + "Name") == "ResultFooter");
        Assert.DoesNotContain(text.Ancestors(), element => element.Name.LocalName == "ScrollViewer");
    }

    /// <summary>Czytnik ekranu czyta ostrzeżenie razem z przyciskiem banera, który w kolejności jest przed tekstem.</summary>
    [Fact]
    public void Banner_RestartButton_HelpTextIsWarning()
        => MainViewModelTests.RunOnSta(() =>
        {
            var harness = new BannerHarness().Report(GuiOperation.Apply, Item("a.b"));
            var banner = LoadPart("MainWindow.xaml", "ExplorerBanner", new { ExplorerBanner = harness.Banner });

            var restart = Descendants(banner).OfType<Button>().Single(button => (string)button.Content == GuiText.ExplorerRestartButton);
            Assert.Equal(GuiText.ExplorerRestartText, AutomationProperties.GetHelpText(restart));
        });

    private static void Layout(FrameworkElement element, double width)
    {
        element.Measure(new Size(width, double.PositiveInfinity));
        element.Arrange(new Rect(0, 0, width, element.DesiredSize.Height));
        element.UpdateLayout();
    }

    private static bool HasStyle(Button button, Style style) => ReferenceEquals(button.Style, style) || ReferenceEquals(button.Style?.BasedOn, style);

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
        => LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>().SelectMany(child => new[] { child }.Concat(Descendants(child)));

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static XElement LoadXaml(string file)
    {
        var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "DSOptimizer.sln")))
        {
            directory = directory.Parent;
        }

        return XDocument.Load(Path.Combine(directory.FullName, "src", "DSOptimizer.App", file)).Root!;
    }

    /// <summary>Wycina nazwany element z pliku XAML okna (całego okna nie da się tu utworzyć bez zasobów aplikacji) i podpina model.</summary>
    private static Grid LoadPart(string file, string name, object dataContext)
    {
        var window = LoadXaml(file);
        XNamespace ui = window.GetDefaultNamespace();
        var part = window.Descendants().Single(element => (string?)element.Attribute(X + "Name") == name);
        // Pierwsze użycie Application rejestruje schemat pack:, którego wymaga Source niżej.
        Assert.IsType<ResourceDictionary>(Application.LoadComponent(new Uri("/DSOptimizer;component/Themes/Tokens.xaml", UriKind.Relative)));
        var host = new XElement(
            ui + "Grid",
            window.Attributes().Where(attribute => attribute.IsNamespaceDeclaration),
            new XElement(
                ui + "Grid.Resources",
                new XElement(
                    ui + "ResourceDictionary",
                    new XElement(
                        ui + "ResourceDictionary.MergedDictionaries",
                        new XElement(ui + "ResourceDictionary", new XAttribute("Source", "pack://application:,,,/DSOptimizer;component/Themes/Tokens.xaml"))),
                    new XElement(ui + "BooleanToVisibilityConverter", new XAttribute(X + "Key", "BoolToVisibility")))),
            part);
        var xaml = host.ToString();
        foreach (var space in new[] { "Gui", "ViewModels", "Views" })
        {
            xaml = xaml.Replace($"clr-namespace:DSOptimizer.App.{space}\"", $"clr-namespace:DSOptimizer.App.{space};assembly=DSOptimizer\"");
        }

        var root = (Grid)XamlReader.Parse(xaml);
        root.DataContext = dataContext;
        // Wiązania bez okna liczą się dopiero w kolejce dispatchera.
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);
        return root;
    }

    // ---- Baner ------------------------------------------------------------------------------------------------------------------

    private sealed class BannerHarness
    {
        private readonly PendingEffects _pending = new();

        public BannerHarness()
        {
            Banner = new ExplorerBannerViewModel(
                _pending,
                () =>
                {
                    Restarts++;
                    return Task.CompletedTask;
                },
                () => !Busy && !Confirming);
        }

        public ExplorerBannerViewModel Banner { get; }

        public int Restarts { get; private set; }

        public bool Busy { get; set; }

        public bool Confirming { get; set; }

        public BannerHarness Report(GuiOperation operation, TweakResult result)
        {
            _pending.Apply(new GuiOperationReport { TweakId = result.TweakId, Operation = operation, Result = result });
            Banner.Refresh();
            return this;
        }

        public BannerHarness Restarted(TweakOutcome outcome) => Report(GuiOperation.Execute, Item(PendingEffects.RestartExplorerId, null, outcome));
    }

    [Fact]
    public void Banner_Start_Hidden() => Assert.False(new BannerHarness().Banner.IsVisible);

    [Fact]
    public void SingleItemApplied_BannerVisible()
    {
        var harness = new BannerHarness().Report(GuiOperation.Apply, Item("a.b"));

        Assert.True(harness.Banner.IsVisible);
        Assert.True(harness.Banner.ShowRestart);
        Assert.Equal(GuiText.ExplorerRestartTitle(1), harness.Banner.Title);
        Assert.Equal(GuiText.ExplorerRestartText, harness.Banner.Text);

        harness.Banner.RestartCommand.Execute(null);
        Assert.Equal(1, harness.Restarts);
    }

    [Fact]
    public void UndoFromHistory_BannerVisible()
        => Assert.True(new BannerHarness().Report(GuiOperation.Undo, Item("a.b", outcome: TweakOutcome.Undone)).Banner.IsVisible);

    [Fact]
    public void RestartExecuted_BannerHidden()
        => Assert.False(new BannerHarness().Report(GuiOperation.Apply, Item("a.b")).Restarted(TweakOutcome.Executed).Banner.IsVisible);

    [Fact]
    public void RestartFailed_BannerStays()
        => Assert.True(new BannerHarness().Report(GuiOperation.Apply, Item("a.b")).Restarted(TweakOutcome.Failed).Banner.IsVisible);

    [Fact]
    public void Hide_ThenNewChange_ShowsAgain()
    {
        var harness = new BannerHarness().Report(GuiOperation.Apply, Item("a.b"));

        harness.Banner.HideCommand.Execute(null);
        Assert.False(harness.Banner.IsVisible);

        // Raport, który nie zmienia liczników (ta sama pozycja jeszcze raz), nie przywraca banera.
        harness.Report(GuiOperation.Apply, Item("a.b"));
        Assert.False(harness.Banner.IsVisible);

        harness.Report(GuiOperation.Apply, Item("a.c"));
        Assert.True(harness.Banner.IsVisible);
        Assert.Equal(GuiText.ExplorerRestartTitle(2), harness.Banner.Title);
    }

    [Fact]
    public void SignInOnly_NoRestartButton()
    {
        var harness = new BannerHarness().Report(GuiOperation.Apply, Item("a.b", EffectAfter.SignIn));

        Assert.True(harness.Banner.IsVisible);
        Assert.False(harness.Banner.ShowRestart);
        Assert.False(harness.Banner.RestartCommand.CanExecute(null));
        Assert.Equal(GuiText.SignInTitle, harness.Banner.Title);
        Assert.Equal(GuiText.SignInText(1), harness.Banner.Text);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void BusyOrConfirming_RestartDisabled(bool busy, bool confirming)
    {
        var harness = new BannerHarness().Report(GuiOperation.Apply, Item("a.b"));
        var notified = 0;
        harness.Banner.RestartCommand.CanExecuteChanged += (_, _) => notified++;
        harness.Busy = busy;
        harness.Confirming = confirming;
        harness.Banner.RefreshCanRestart();

        Assert.Equal(1, notified);
        Assert.False(harness.Banner.RestartCommand.CanExecute(null));
        harness.Banner.RestartCommand.Execute(null);
        Assert.Equal(0, harness.Restarts);
        Assert.True(harness.Banner.IsVisible);
    }

    // ---- MainViewModel na podstawionym katalogu ---------------------------------------------------------------------------------

    [Fact]
    public void SandboxItem_AppliedAndUndone_BannerFollows()
        => RunIsolated(withRestartAction: true, (vm, scripts, dialogs) =>
        {
            Assert.False(vm.ExplorerBanner.IsVisible);

            MainViewModelTests.Wait(vm.RunAsync(First, GuiOperation.Apply));
            Assert.Equal(DetectionState.Applied, FindItem(vm, First).State);
            Assert.True(vm.ExplorerBanner.IsVisible);

            MainViewModelTests.Wait(vm.RunAsync(First, GuiOperation.Undo));
            Assert.Equal(DetectionState.NotApplied, FindItem(vm, First).State);
            Assert.False(vm.ExplorerBanner.IsVisible);
            Assert.Empty(scripts.Calls);
            Assert.Empty(dialogs.Confirms);
        });

    [Fact]
    public void RestartFromBanner_RunsActionOnceWithoutSecondConfirmation()
        => RunIsolated(withRestartAction: true, (vm, scripts, dialogs) =>
        {
            MainViewModelTests.Wait(vm.RunAsync(First, GuiOperation.Apply));
            Assert.Empty(scripts.Calls);
            Assert.True(vm.ExplorerBanner.RestartCommand.CanExecute(null));

            MainViewModelTests.Wait(vm.ExplorerBanner.RestartCommand.ExecuteAsync(null));

            Assert.Equal(new[] { Marker }, scripts.Calls);
            Assert.Empty(dialogs.Confirms);
            Assert.False(vm.ExplorerBanner.IsVisible);
            Assert.False(vm.IsBusy);
            Assert.DoesNotContain(vm.LogLines, line => line.Level == GuiLogLevel.Error);
        });

    /// <summary>Kliknięcie w wyniku serii: ta sama akcja raz, po zamknięciu okna; w potwierdzeniu i w trakcie serii przycisk banera jest nieaktywny.</summary>
    [Fact]
    public void RestartFromSeriesResult_RunsActionOnceAfterWindowCloses()
        => RunIsolated(withRestartAction: true, (vm, scripts, dialogs) =>
        {
            MainViewModelTests.Wait(vm.RunAsync(First, GuiOperation.Apply));
            var enabled = new List<bool>();
            var callsInWindow = -1;
            dialogs.Confirming = () => enabled.Add(vm.ExplorerBanner.RestartCommand.CanExecute(null));
            dialogs.Result = () =>
            {
                enabled.Add(vm.ExplorerBanner.RestartCommand.CanExecute(null));
                callsInWindow = scripts.Calls.Count;
            };

            ApplySeries(vm, Second, Third);

            Assert.Equal(new[] { true }, dialogs.Offers);
            Assert.Equal(new[] { false, false }, enabled);
            Assert.Equal(0, callsInWindow);
            Assert.Equal(new[] { Marker }, scripts.Calls);
            Assert.Empty(dialogs.Confirms);
            Assert.False(vm.ExplorerBanner.IsVisible);
        });

    [Fact]
    public void Series_CatalogWithoutRestartAction_NotOffered()
        => RunIsolated(withRestartAction: false, (vm, scripts, dialogs) =>
        {
            dialogs.RequestRestart = false;

            ApplySeries(vm, Second, Third);

            Assert.Equal(new[] { false }, dialogs.Offers);
            Assert.Empty(scripts.Calls);
            Assert.True(vm.ExplorerBanner.IsVisible);
        });

    private static void ApplySeries(MainViewModel vm, params string[] ids)
    {
        foreach (var id in ids)
        {
            FindItem(vm, id).SetState(DetectionState.NotApplied);
            FindItem(vm, id).IsSelected = true;
        }

        MainViewModelTests.Wait(vm.ApplySelectedCommand.ExecuteAsync(null));
        Assert.All(ids, id => Assert.Equal(DetectionState.Applied, FindItem(vm, id).State));
    }

    private static ItemViewModel FindItem(MainViewModel vm, string id)
        => vm.Categories.SelectMany(category => category.Items).Single(item => item.Id == id);

    private static void RunIsolated(bool withRestartAction, Action<MainViewModel, RecordingScriptRunner, FakeSeriesDialogs> body)
        => MainViewModelTests.RunOnSta(() =>
        {
            using var temp = new TempDirectory();
            using var sandbox = new RegistrySandbox();
            // Klucz piaskownicy istnieje przed zmianą, więc cofnięcie nie kasuje niczego nad nim.
            sandbox.OpenOrCreate().Dispose();
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));

            // Ta sama gałąź co HKCU tego procesu (tam sprząta RegistrySandbox), niezależnie od konta zalogowanego w konsoli.
            var path = sandbox.HkuPath(WindowsIdentity.GetCurrent().User!.Value);
            var definitions = new[] { First, Second, Third }.Select(id => Tweak(id, path)).ToList();
            if (withRestartAction)
            {
                definitions.Add(new TweakDefinition
                {
                    Id = PendingEffects.RestartExplorerId,
                    Category = "tools",
                    Kind = TweakKind.Action,
                    Title = "Restart (marker)",
                    Risk = RiskLevel.Safe,
                    Scope = TweakScope.Machine,
                    Script = new ScriptSet { Apply = Marker },
                });
            }

            var scripts = new RecordingScriptRunner(Marker);
            var dialogs = new FakeSeriesDialogs();
            var vm = MainViewModelTests.Create(temp, seriesDialogs: dialogs, catalog: new LoadedCatalog(definitions, "sha256:test"), scripts: scripts);
            body(vm, scripts, dialogs);
        });

    private static TweakDefinition Tweak(string id, string path) => new()
    {
        Id = id,
        Category = "ux",
        Kind = TweakKind.Tweak,
        Title = id,
        Risk = RiskLevel.Safe,
        Scope = TweakScope.Machine,
        EffectAfter = EffectAfter.ExplorerRestart,
        Registry = new[] { new RegistryEntry { Path = path, Name = id, Value = RegValue.FromDWord(1), Original = RegValue.Absent } },
    };

    /// <summary>Okno serii bez okna: od razu zgoda, przebieg i „Uruchom ponownie Eksplorator” w wyniku (gdy było podane).</summary>
    private sealed class FakeSeriesDialogs : ISeriesDialogs
    {
        public List<SeriesConfirmation> Confirms { get; } = new();

        public List<bool> Offers { get; } = new();

        public bool RequestRestart { get; set; } = true;

        public Action Confirming { get; set; } = () => { };

        public Action Result { get; set; } = () => { };

        public Task<bool> ConfirmAsync(SeriesConfirmation confirmation)
        {
            Confirms.Add(confirmation);
            return Task.FromResult(false);
        }

        public async Task<SeriesDialogResult> RunSeriesAsync(
            SeriesConfirmation confirmation, Func<IProgress<BatchStepEvent>, BatchStop, Task<GuiOperationReport>> run, bool offerExplorerRestart = false)
        {
            Offers.Add(offerExplorerRestart);
            Confirming();
            var report = await run(new Progress<BatchStepEvent>(), new BatchStop()).ConfigureAwait(true);
            Result();
            return new SeriesDialogResult(report, false, RequestRestart);
        }

        public Task<SeriesDialogResult> RunActionAsync(SeriesConfirmation confirmation, Func<IProgress<ActionProgress>, CancellationToken, Task<GuiOperationReport>> run)
            => throw new NotSupportedException();

        public Task<bool> ConfirmRestartAsync() => throw new NotSupportedException();

        public Task<bool> ConfirmContinueWithoutRestorePointAsync(string reason) => throw new NotSupportedException();
    }
}
