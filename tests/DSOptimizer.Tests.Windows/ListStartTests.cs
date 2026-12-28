using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;
using DSOptimizer.App.ViewModels;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Apps;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Install;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Windows.Support;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>
/// Nowa zawartość listy zaczyna się od góry (kategoria, grupa, wyszukiwanie), a zaznaczanie, odczyt i praca w tle nie ruszają
/// przewinięcia. Lista to prawdziwy element z pliku widoku ze stylem strony, z prawdziwym modelem i fałszywą sesją.
/// </summary>
[Trait("Category", "Windows")]
public class ListStartTests
{
    private const double Scrolled = 40;
    private const double ViewHeight = 60;

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static readonly WingetStatus Ready = new(WingetState.Ready, "v1.11.510", "winget działa (wersja v1.11.510).");

    private sealed class InstallPageFake : IInstallPageSession
    {
        public AppsInstallCatalog Catalog { get; } = AppsInstallCatalog.Load(BuiltInCatalog.AppsInstallSource.Json);

        public InstallPageState Load()
            => new(InstallPage.CatalogRows(Catalog, Array.Empty<InstalledApp>(), Ready, listRead: true), Ready, Array.Empty<string>());

        public InstallSearchResult Search(string query)
            => new(InstallPage.SearchRows(new[] { new WingetSearchRow("Program", "Test.Program", "1.0", true) }, Catalog, Ready), null, Array.Empty<string>());
    }

    private static void WithInstall(Action<InstallViewModel, ListBox> body) => MainViewModelTests.RunOnSta(() => OnDispatcher(() =>
    {
        var vm = new InstallViewModel(new InstallPageFake(), _ => Task.CompletedTask, () => { }, (_, _) => { }, new FixedClock());
        MainViewModelTests.Wait(vm.EnterAsync());
        body(vm, LoadList("InstallView.xaml", "InstallList", vm));
    }));

    private static InstallCategoryOption Category(InstallViewModel vm, InstallCategory category) => vm.Categories.Single(option => option.Category == category);

    [Fact]
    public void Install_CategoryChange_StartsAtTop() => WithInstall((vm, list) =>
    {
        vm.SelectedCategory = Category(vm, InstallCategory.Tools);
        Scroll(list);
        vm.SelectedCategory = Category(vm, InstallCategory.Hardware);
        AssertAtTop(list);
    });

    [Fact]
    public void Install_SearchAndWingetResults_StartAtTop() => WithInstall((vm, list) =>
    {
        Scroll(list);
        vm.SearchText = "a";
        AssertAtTop(list);

        Scroll(list);
        vm.SearchText = "e";
        AssertAtTop(list);

        Scroll(list);
        MainViewModelTests.Wait(vm.SearchCommand.ExecuteAsync(null));
        Assert.Single(vm.WingetResults);
        AssertAtTop(list);

        Scroll(list);
        vm.SearchText = string.Empty;
        AssertAtTop(list);
    });

    [Fact]
    public void Install_SelectionRefreshAndBusy_KeepScroll() => WithInstall((vm, list) =>
    {
        vm.SelectedCategory = Category(vm, InstallCategory.Tools);
        Scroll(list);

        vm.VisibleRows[2].IsSelected = true;
        vm.SelectedRow = vm.VisibleRows[2];
        AssertScrolled(list);

        MainViewModelTests.Wait(vm.RefreshAsync());
        AssertScrolled(list);

        vm.IsBusy = true;
        vm.IsBusy = false;
        AssertScrolled(list);
    });

    /// <summary>„Pokaż RustDesk”: przewinięcie do wiersza jest po powrocie na górę, więc to ono wygrywa.</summary>
    [Fact]
    public void Install_RowReveal_WinsOverStart() => WithInstall((vm, list) =>
    {
        vm.SelectedCategory = Category(vm, InstallCategory.Tools);
        var last = vm.VisibleRows[vm.VisibleRows.Count - 1];
        Pump(list);
        list.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => list.ScrollIntoView(last)));
        Pump(list);
        var viewer = Viewer(list);
        Assert.Equal(viewer.ScrollableHeight, viewer.VerticalOffset, 1);
    });

    [Fact]
    public void Apps_GroupAndSearch_StartAtTop_RefreshAndSelectionKeepScroll() => SelectSuggestedTests.WithApps(
        apps => OnDispatcher(() =>
        {
            MainViewModelTests.Wait(apps.RefreshAsync());
            var list = LoadList("AppsView.xaml", "AppList", apps);

            Scroll(list);
            apps.VisibleRows[2].IsSelected = true;
            MainViewModelTests.Wait(apps.RefreshAsync());
            AssertScrolled(list);

            apps.SelectedGroup = AppGroup.Other;
            AssertAtTop(list);

            Scroll(list);
            apps.SearchText = "contoso";
            AssertAtTop(list);
        }),
        new[]
        {
            "Microsoft.Copilot", "Microsoft.MicrosoftSolitaireCollection", "Clipchamp.Clipchamp", "Microsoft.GamingApp", "Microsoft.MicrosoftOfficeHub",
            "Microsoft.Todos", "Microsoft.Getstarted", "Microsoft.WindowsFeedbackHub", "Microsoft.PowerAutomateDesktop",
        }.Concat(Enumerable.Range(0, 12).Select(i => $"Contoso.App{i}")).Select(package => SelectSuggestedTests.Store(package, package)).ToArray());

    [Fact]
    public void Catalog_CategoryAndSearch_StartAtTop_StateChangeKeepsScroll() => MainViewModelTests.RunOnSta(() => OnDispatcher(() =>
    {
        using var temp = new TempDirectory();
        var vm = MainViewModelTests.Create(temp);
        CategoryViewModel Named(string id) => vm.Categories.Single(category => category.Id == id);
        vm.SelectedPage = Named("privacy");
        var list = LoadList("MainWindow.xaml", "ItemList", vm);

        Scroll(list);
        Named("privacy").Items.First(item => item.IsTweak).IsSelected = true;
        Named("privacy").Items.First(item => item.IsTweak).SetState(DetectionState.Applied);
        AssertScrolled(list);

        vm.SelectedPage = Named(GuiNav.ServicePageId);
        AssertAtTop(list);

        Scroll(list);
        vm.SearchText = "a";
        AssertAtTop(list);

        Scroll(list);
        vm.SearchText = "e";
        AssertAtTop(list);

        // Wejście do widoku „Zaznaczone” i wyjście z niego.
        vm.SearchText = string.Empty;
        foreach (var item in Named("privacy").Items.Where(item => item.IsTweak))
        {
            item.IsSelected = true;
        }

        Scroll(list);
        vm.ShowFilter = ShowFilter.Selected;
        AssertAtTop(list);

        Scroll(list);
        vm.ShowFilter = ShowFilter.All;
        AssertAtTop(list);
    }));

    // ---- Lista z pliku widoku ---------------------------------------------------------------------------------------------------

    /// <summary>Kontynuacje <c>await</c> wracają na wątek listy, jak w oknie.</summary>
    private static void OnDispatcher(Action body)
    {
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        body();
    }

    /// <summary>Element listy z pliku widoku ze wszystkimi wiązaniami; bez obsługi zdarzeń i szablonów wierszy (zależą od kodu i zasobów okna).</summary>
    private static ListBox LoadList(string file, string name, object dataContext)
    {
        var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "DSOptimizer.sln")))
        {
            directory = directory.Parent;
        }

        var folder = Path.Combine(directory.FullName, "src", "DSOptimizer.App");
        var root = XDocument.Load(file == "MainWindow.xaml" ? Path.Combine(folder, file) : Path.Combine(folder, "Views", file)).Root!;
        XNamespace ui = root.GetDefaultNamespace();
        var list = new XElement(root.Descendants(ui + "ListBox").Single(element => (string?)element.Attribute(X + "Name") == name));
        list.Attributes()
            .Where(attribute => attribute.Value.StartsWith("On", StringComparison.Ordinal) || attribute.Name.LocalName is "ItemTemplate" or "ItemContainerStyle" or "ItemContainerStyleSelector")
            .Remove();
        list.Element(ui + "ListBox.GroupStyle")?.Remove();

        // Pierwsze użycie Application rejestruje schemat pack:, którego wymaga Source niżej.
        Assert.IsType<ResourceDictionary>(Application.LoadComponent(new Uri("/DSOptimizer;component/Themes/Tokens.xaml", UriKind.Relative)));
        var host = new XElement(
            ui + "Grid",
            root.Attributes().Where(attribute => attribute.IsNamespaceDeclaration),
            new XElement(
                ui + "Grid.Resources",
                new XElement(ui + "ResourceDictionary", new XAttribute("Source", "pack://application:,,,/DSOptimizer;component/Themes/Tokens.xaml"))),
            list);
        var xaml = host.ToString();
        foreach (var space in new[] { "Gui", "ViewModels", "Views" })
        {
            xaml = xaml.Replace($"clr-namespace:DSOptimizer.App.{space}\"", $"clr-namespace:DSOptimizer.App.{space};assembly=DSOptimizer\"");
        }

        var grid = (Grid)XamlReader.Parse(xaml);
        grid.DataContext = dataContext;
        var box = grid.Children.OfType<ListBox>().Single();
        Pump(box);
        return box;
    }

    /// <summary>Układ i kolejka dispatchera, jak w oknie; wysokość na kilka wierszy, więc każda użyta lista się nie mieści.</summary>
    private static void Pump(ListBox list)
    {
        var host = (Grid)list.Parent;
        for (var i = 0; i < 2; i++)
        {
            host.Measure(new Size(420, ViewHeight));
            host.Arrange(new Rect(0, 0, 420, ViewHeight));
            host.UpdateLayout();
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);
        }
    }

    private static ScrollViewer Viewer(ListBox list) => Assert.IsType<ScrollViewer>(VisualTreeHelper.GetChild(list, 0));

    private static void Scroll(ListBox list)
    {
        Pump(list);
        Viewer(list).ScrollToVerticalOffset(Scrolled);
        AssertScrolled(list);
    }

    private static void AssertScrolled(ListBox list)
    {
        Pump(list);
        Assert.Equal(Scrolled, Viewer(list).VerticalOffset);
    }

    private static void AssertAtTop(ListBox list)
    {
        Pump(list);
        Assert.True(Viewer(list).ScrollableHeight > Scrolled, "Nowa lista ma się nie mieścić, inaczej test niczego nie sprawdza.");
        Assert.Equal(0, Viewer(list).VerticalOffset);
    }
}