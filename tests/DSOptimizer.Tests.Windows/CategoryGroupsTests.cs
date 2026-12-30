using System.Linq;
using System.Windows.Data;
using DSOptimizer.App.ViewModels;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Windows.Support;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>
/// Grupy tematyczne w listach: „Prywatność i AI” ma cztery grupy z licznikami w kolejności katalogu, inne kategorie zostają przy sekcjach
/// „Ustawienia”/„Akcje”, a wyniki wyszukiwania mają nagłówki „Kategoria · grupa”. Pozycja bez grupy cofa kategorię do sekcji.
/// </summary>
[Trait("Category", "Windows")]
public class CategoryGroupsTests
{
    [Fact]
    public void Privacy_FourGroupsInDefinedOrder()
    {
        MainViewModelTests.RunOnSta(() =>
        {
            using var temp = new TempDirectory();
            var vm = MainViewModelTests.Create(temp);
            var privacy = Cat(vm, "privacy");

            Assert.Equal(CategoryListGrouping.CatalogGroups, privacy.Grouping);
            Assert.Equal(
                new[] { "Start, wyszukiwanie i Widżety", "Reklamy i sugestie", "Telemetria i diagnostyka", "Funkcje AI" },
                privacy.Groups.Select(group => group.Title));
            Assert.Equal(
                new[] { "privacy.widgets", "privacy.search-web-results", "privacy.start-recommendations", "privacy.start-recommended-section" },
                privacy.Items.Take(4).Select(item => item.Id));
            Assert.Equal(
                privacy.Groups,
                privacy.ItemsView.Groups.Cast<CollectionViewGroup>().Select(group => group.Name));
        });
    }

    [Fact]
    public void GroupCounter_FollowsState()
    {
        MainViewModelTests.RunOnSta(() =>
        {
            using var temp = new TempDirectory();
            var vm = MainViewModelTests.Create(temp);
            var start = Cat(vm, "privacy").Groups[0];
            Assert.Equal("0/4", start.CounterText);
            var notified = 0;
            start.PropertyChanged += (_, e) => notified += e.PropertyName == nameof(ListGroupViewModel.CounterText) ? 1 : 0;

            Item(vm, "privacy.widgets").SetState(DetectionState.Applied);

            Assert.Equal("1/4", start.CounterText);
            Assert.Equal("1 z 4 ustawień zastosowanych", start.CounterDescription);
            Assert.True(start.HasCounter);
            Assert.True(notified > 0, "Zmiana stanu pozycji ma odświeżyć licznik grupy (PropertyChanged CounterText).");
        });
    }

    [Fact]
    public void Perf_KeepsSections()
    {
        MainViewModelTests.RunOnSta(() =>
        {
            using var temp = new TempDirectory();
            var vm = MainViewModelTests.Create(temp);
            var perf = Cat(vm, "perf");

            vm.SelectedPage = perf;

            Assert.Equal(CategoryListGrouping.Sections, perf.Grouping);
            Assert.Empty(perf.Groups);
            Assert.False(vm.ShowsGroupHeader);

            vm.SelectedPage = Cat(vm, "privacy");
            Assert.True(vm.ShowsGroupHeader);
        });
    }

    [Fact]
    public void ServicePage_GroupsByCategories()
    {
        MainViewModelTests.RunOnSta(() =>
        {
            using var temp = new TempDirectory();
            var vm = MainViewModelTests.Create(temp);
            var service = vm.Categories.Single(c => c.IsService);

            Assert.Equal(CategoryListGrouping.Categories, service.Grouping);
            Assert.Empty(service.Groups);
        });
    }

    [Fact]
    public void SearchResults_HeaderIsCategoryAndGroup()
    {
        MainViewModelTests.RunOnSta(() =>
        {
            using var temp = new TempDirectory();
            var vm = MainViewModelTests.Create(temp);
            vm.SelectedPage = Cat(vm, "perf");

            vm.SearchText = "widzety";

            Assert.False(vm.ShowsGroupHeader);
            Assert.Equal("Prywatność i AI · Start, wyszukiwanie i Widżety", ((CollectionViewGroup)vm.SearchResultsView.Groups[0]).Name);
            Assert.Equal("Wydajność", Item(vm, "perf.sysmain").ResultsHeader);
        });
    }

    [Fact]
    public void CategoryWithItemMissingGroup_FallsBackToSections()
    {
        MainViewModelTests.RunOnSta(() =>
        {
            using var temp = new TempDirectory();
            var vm = MainViewModelTests.Create(temp);
            var withoutGroup = Item(vm, "privacy.widgets").Definition with { Group = null };
            var page = new NavCategoryPage("privacy", "x", new[] { new GuiCategory("privacy", "x", new[] { withoutGroup }) }, false);

            var category = new CategoryViewModel(page, vm);

            Assert.Equal(CategoryListGrouping.Sections, category.Grouping);
            Assert.Empty(category.Groups);
            Assert.Single(category.Items);
            Assert.Equal(new ListSection("Ustawienia", null), ((CollectionViewGroup)category.ItemsView.Groups[0]).Name);
        });
    }

    [Theory]
    [InlineData("net")]
    [InlineData("sec")]
    public void ActionsSection_SaysNoUndoOnce(string id)
    {
        MainViewModelTests.RunOnSta(() =>
        {
            using var temp = new TempDirectory();
            var category = Cat(MainViewModelTests.Create(temp), id);

            Assert.Equal(
                new[] { new ListSection("Ustawienia", null), new ListSection("Akcje", "uruchamiane od razu po potwierdzeniu, bez cofania") },
                category.ItemsView.Groups.Cast<CollectionViewGroup>().Select(group => group.Name));
        });
    }

    /// <summary>Wiersz akcji nie mówi już o braku cofania, więc każda akcja katalogu musi stać w sekcji, której nagłówek to mówi.</summary>
    [Fact]
    public void EveryAction_IsUnderHeaderWithNote_AndNothingElseIs()
    {
        MainViewModelTests.RunOnSta(() =>
        {
            using var temp = new TempDirectory();
            var vm = MainViewModelTests.Create(temp);

            var underNote = vm.Categories
                .SelectMany(category => category.ItemsView.Groups.Cast<CollectionViewGroup>())
                .Where(group => group.Name is ListSection { Note: not null })
                .SelectMany(group => group.Items.Cast<ItemViewModel>())
                .Select(item => item.Id);
            var actions = vm.Categories.SelectMany(category => category.Items).Where(item => item.Definition.Kind == TweakKind.Action).Select(item => item.Id).ToList();
            Assert.NotEmpty(actions);
            Assert.Equal(actions.OrderBy(id => id), underNote.OrderBy(id => id));
        });
    }

    /// <summary>Stały nagłówek grupy jest tylko nad stroną z grupami tematycznymi: wejście w wyniki i wyjście z nich zgłasza zmianę.</summary>
    [Fact]
    public void ShowsGroupHeader_OnlyOutsideResults_NotifiesOnSearch()
    {
        MainViewModelTests.RunOnSta(() =>
        {
            using var temp = new TempDirectory();
            var vm = MainViewModelTests.Create(temp);
            vm.SelectedPage = Cat(vm, "privacy");
            var seen = new System.Collections.Generic.List<bool>();
            vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.ShowsGroupHeader))
                {
                    seen.Add(vm.ShowsGroupHeader);
                }
            };

            vm.SearchText = "widzety";
            Assert.False(vm.ShowsGroupHeader);
            vm.SearchText = string.Empty;
            Assert.True(vm.ShowsGroupHeader);
            vm.ShowFilter = ShowFilter.Selected;
            Assert.False(vm.ShowsGroupHeader);
            vm.SelectedPage = vm.Specification;
            Assert.False(vm.ShowsGroupHeader);
            Assert.Contains(false, seen);
            Assert.Contains(true, seen);
        });
    }

    private static CategoryViewModel Cat(MainViewModel vm, string id) => vm.Categories.Single(category => category.Id == id);

    private static ItemViewModel Item(MainViewModel vm, string id) => vm.Categories.SelectMany(category => category.Items).Single(item => item.Id == id);
}
