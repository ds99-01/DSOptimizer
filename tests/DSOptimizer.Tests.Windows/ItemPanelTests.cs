using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using DSOptimizer.App.ViewModels;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Windows.Support;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>Wiersz listy i panel pozycji: podpis tylko przy stanie niedomyślnym, fakty pod tytułem raz, a czytnik ekranu zawsze słyszy stan.</summary>
[Trait("Category", "Windows")]
public class ItemPanelTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Theory]
    [InlineData(DetectionState.NotApplied, false)]
    [InlineData(DetectionState.Applied, true)]
    [InlineData(DetectionState.Partial, true)]
    [InlineData(DetectionState.NotSupported, true)]
    [InlineData(DetectionState.Unknown, true)]
    public void RowSubtitle_OnlyForStateWorthSaying(DetectionState state, bool shown) => Run(Tweak(), item =>
    {
        Assert.True(item.HasRowSubtitle);
        Assert.Equal("Sprawdzanie…", item.RowSubtitle);

        item.SetState(state);

        Assert.Equal(shown, item.HasRowSubtitle);
        Assert.Equal("Pozycja testu, " + GuiText.StateName(state), item.AutomationName);
    });

    /// <summary>„Odśwież”: do nowego wyniku wiersz i fakty zostają jak były, więc lista nie skacze. Czytnik ekranu słyszy, że trwa sprawdzanie.</summary>
    [Theory]
    [InlineData(DetectionState.NotApplied, false)]
    [InlineData(DetectionState.Applied, true)]
    [InlineData(DetectionState.NotSupported, true)]
    public void Refresh_KeepsRowUntilNewState(DetectionState state, bool shown) => Run(Tweak() with { Suggested = true, Risk = RiskLevel.Caution }, item =>
    {
        item.SetState(state);
        item.IsSelected = true;
        var before = (item.HasRowSubtitle, item.RowSubtitle, item.RowWords, item.FactsText);
        Assert.Equal(shown, item.HasRowSubtitle);

        item.SetChecking();

        Assert.Equal(before, (item.HasRowSubtitle, item.RowSubtitle, item.RowWords, item.FactsText));
        Assert.StartsWith("Pozycja testu, Sprawdzanie…", item.AutomationName, StringComparison.Ordinal);

        item.SetState(DetectionState.Applied);
        Assert.Equal("Zastosowane", item.RowSubtitle);
        Assert.True(item.HasRowSubtitle);
        Assert.Equal("Pozycja testu, Zastosowane, Sugerowana", item.AutomationName);
    });

    [Fact]
    public void RowSubtitle_WaitingForRestart_IsShown() => Run(Tweak(), item =>
    {
        item.SetState(DetectionState.NotApplied);
        var changed = Changes(item);

        item.PendingReboot = RebootPendingKind.Undone;

        Assert.True(item.HasRowSubtitle);
        Assert.Contains(nameof(ItemViewModel.HasRowSubtitle), changed);
        Assert.Contains(nameof(ItemViewModel.FactsText), changed);
        Assert.Equal("\u00A0· Cofnięta, czeka na restart", item.FactsText);
    });

    /// <summary>Brak cofania akcji mówi nagłówek sekcji, panel i czytnik ekranu; wiersz ma podpis tylko wtedy, gdy coś czeka na restart.</summary>
    [Fact]
    public void Action_NoSubtitle_UnlessWaitingForRestart() => Run(Tweak() with { Kind = TweakKind.Action }, item =>
    {
        Assert.Equal(string.Empty, item.RowSubtitle);
        Assert.False(item.HasRowSubtitle);
        Assert.Equal("Pozycja testu, Bez cofania", item.AutomationName);
        Assert.Equal("\u00A0· Bez cofania", item.FactsText);
        var changed = Changes(item);

        item.PendingReboot = RebootPendingKind.Applied;

        Assert.True(item.HasRowSubtitle);
        Assert.Equal("Czeka na restart", item.RowSubtitle);
        Assert.Contains(nameof(ItemViewModel.HasRowSubtitle), changed);
        Assert.Equal("Pozycja testu, Bez cofania, Czeka na restart", item.AutomationName);
    });

    [Theory]
    [InlineData(DetectionState.NotApplied, "Wyłączona – punkty przywracania nie powstają")]
    [InlineData(DetectionState.Applied, "Zastosowane")]
    [InlineData(DetectionState.Unknown, "Nieznany (błąd detekcji)")]
    public void SystemProtection_OffSaysWhatItMeans(DetectionState state, string subtitle)
        => Run(Tweak() with { Id = GuiNav.SystemProtectionId, Category = "repair" }, item =>
        {
            item.SetState(state);

            Assert.True(item.HasRowSubtitle);
            Assert.Equal(subtitle, item.RowSubtitle);
            Assert.Equal("Pozycja testu, " + subtitle, item.AutomationName);
        });

    [Fact]
    public void Panel_SubtitleSaysWhatItDoes() => Run(Tweak() with { Kind = TweakKind.Panel }, item =>
    {
        Assert.True(item.HasRowSubtitle);
        Assert.Equal("Otwiera okno systemowe", item.RowSubtitle);
        Assert.Equal("Pozycja testu, Otwiera okno systemowe", item.AutomationName);
        Assert.Equal(string.Empty, item.FactsText);
    });

    [Fact]
    public void Action_SaysThereIsNoUndo() => Run(Tweak() with { Kind = TweakKind.Action }, item =>
    {
        Assert.Equal("Pozycja testu, Bez cofania", item.AutomationName);
        Assert.Equal("\u00A0· Bez cofania", item.FactsText);
    });

    /// <summary>Ryzyko jest jedynym faktem: nic za kreskami, także bez wiszącej kropki. Zaznaczenie dopisuje fakt od razu.</summary>
    [Fact]
    public void Facts_FollowSelectionAndState() => Run(Tweak(), item =>
    {
        item.SetState(DetectionState.NotApplied);
        Assert.Equal(string.Empty, item.FactsText);

        var changed = Changes(item);
        item.IsSelected = true;
        Assert.Contains(nameof(ItemViewModel.FactsText), changed);
        Assert.Equal("\u00A0· Zaznaczona", item.FactsText);

        item.SetState(DetectionState.Applied);
        Assert.Equal("\u00A0· Zastosowane\u00A0· Zaznaczona do cofnięcia", item.FactsText);
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("\u00A0· Applied\u00A0· Selected to undo", item.FactsText);
        }
    });

    /// <summary>„Nieobsługiwane w tym systemie”: panel nie zachęca do zaznaczenia, bo się nie da, a pozycja nie jest już sugerowana.</summary>
    [Fact]
    public void NotSupported_OffersNothing() => Run(Tweak() with { Suggested = true, Risk = RiskLevel.Caution }, item =>
    {
        item.SetState(DetectionState.NotApplied);
        Assert.Equal("Sugerowane · Ostrożnie", item.RowWords);
        Assert.Equal("Sugerowane", item.RowWordsNarrow);
        Assert.Equal("Pozycja testu, Niezastosowane, Sugerowana", item.AutomationName);

        item.SetState(DetectionState.NotSupported);

        Assert.Equal("\u00A0· Nieobsługiwane w tym systemie", item.FactsText);
        Assert.False(item.ShowsSuggested);
        Assert.Equal("Ostrożnie", item.RowWords);
        Assert.Equal("Ostrożnie", item.RowWordsNarrow);
        Assert.Equal("Pozycja testu, Nieobsługiwane w tym systemie", item.AutomationName);
    });

    [Fact]
    public void Description_NotesAndTechnicalFacts_ComeFromDefinition() => Run(Tweak() with { Summary = "Jeden opis.", Notes = ["Uwaga."], OrganizationNotice = OrganizationNotice.Edge }, item =>
    {
        Assert.Equal("Jeden opis.", item.Summary);
        Assert.Equal("Jeden opis.", item.AutomationHelpText);
        Assert.Equal(new[] { "Uwaga.", "Edge traktuje te ustawienia jako narzucone przez organizację i nie pozwala ich zmienić." }, item.Notes);
        Assert.Equal("Identyfikator", item.TechnicalFacts[item.TechnicalFacts.Count - 1].Name);
    });

    [Fact]
    public void Panel_ShowsRiskTextWarningsNotes_WithoutOldHeadings()
    {
        var panel = Panel();
        var xaml = panel.ToString();

        foreach (var gone in new[] { "Co zyskasz", "Co zmienia", "Restart po zmianie", "SeriesLineText" })
        {
            Assert.DoesNotContain(gone, xaml, StringComparison.Ordinal);
        }

        var order = new[] { "{Binding DetailRiskText,", "{Binding FactsText,", "{Binding Summary}", "{Binding Warnings}", "{Binding Notes}", "{Binding EditionsText}", "{Binding Description}", "{Binding TechnicalFacts}", "OnOpenDocsClick" }
            .Select(text => xaml.IndexOf(text, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, order);
        Assert.Equal(order.OrderBy(position => position), order);
        Assert.Equal("{Binding RiskToolTip}", (string?)panel.Descendants().Single(e => ((string?)e.Attribute("Content"))?.StartsWith("{Binding Risk}", StringComparison.Ordinal) == true).Parent!.Attribute("AutomationProperties.Name"));
    }

    [Fact]
    public void Panel_FullDescriptionOpensDocs()
    {
        var link = Panel().Descendants().Single(e => (string?)e.Attribute("Content") == "{l:T 'Pełny opis'}");

        Assert.Equal("Button", link.Name.LocalName);
        Assert.Equal("OnOpenDocsClick", (string?)link.Attribute("Click"));
        Assert.Contains(link.Ancestors(), e => e.Name.LocalName == "Expander");
    }

    [Fact]
    public void UndoButton_HiddenWhenNothingToUndo()
    {
        var button = Load("MainWindow.xaml").Descendants().Single(e => (string?)e.Attribute("Command") == "{Binding UndoSelectedCommand}");
        var trigger = button.Descendants().Single(e => e.Name.LocalName == "DataTrigger");

        Assert.Equal("{Binding UndoableCount}", (string?)trigger.Attribute("Binding"));
        Assert.Equal("0", (string?)trigger.Attribute("Value"));
        var setter = trigger.Elements().Single();
        Assert.Equal("Visibility", (string?)setter.Attribute("Property"));
        Assert.Equal("Collapsed", (string?)setter.Attribute("Value"));
    }

    [Fact]
    public void Row_SaysSuggestedInWords()
    {
        var row = Load("MainWindow.xaml").Descendants().Single(e => (string?)e.Attribute(X + "Key") == "ItemRowTemplate");

        Assert.DoesNotContain(row.Descendants(), e => e.Name.LocalName == "BrandIcon");
        Assert.Contains(row.Descendants(), e => e.Name.LocalName == "DataTrigger" && (string?)e.Attribute("Binding") == "{Binding KnownState}" && (string?)e.Attribute("Value") == "Applied");
        var words = row.Descendants().Single(e => (string?)e.Attribute(X + "Name") == "RowWords");
        Assert.Contains("GuiText.SuggestedTooltip", words.ToString(), StringComparison.Ordinal);
        Assert.StartsWith("{Binding HasRowSubtitle,", (string?)row.Descendants().Single(e => (string?)e.Attribute(X + "Name") == "AppliedMark").Parent!.Attribute("Visibility"));
    }

    /// <summary>Aplikacje i Autostart: szczegóły techniczne w tym samym rozwijanym polu co w ustawieniach, zwinięte na starcie.</summary>
    [Theory]
    [InlineData("AppsView.xaml", "TechnicalText")]
    [InlineData("AutostartView.xaml", "FileText")]
    public void OtherPages_TechnicalDetailsCollapsed(string view, string text)
    {
        var expander = Load("Views", view).Descendants().Single(e => e.Name.LocalName == "Expander");

        Assert.Equal("{StaticResource TechnicalDetailsExpander}", (string?)expander.Attribute("Style"));
        Assert.Null(expander.Attribute("IsExpanded"));
        Assert.Contains(expander.Descendants(), e => (string?)e.Attribute("Text") == "{Binding " + text + "}");
    }

    private static TweakDefinition Tweak() => new()
    {
        Id = "privacy.test-item",
        Category = "privacy",
        Kind = TweakKind.Tweak,
        Title = "Pozycja testu",
        Summary = "Opis testu.",
        Risk = RiskLevel.Safe,
        Scope = TweakScope.Machine,
    };

    private static void Run(TweakDefinition definition, Action<ItemViewModel> body) => MainViewModelTests.RunOnSta(() =>
    {
        using var temp = new TempDirectory();
        var vm = MainViewModelTests.Create(temp, catalog: new LoadedCatalog(new[] { definition }, "sha256:test"));
        body(vm.Categories.SelectMany(category => category.Items).Single());
    });

    private static List<string?> Changes(ItemViewModel item)
    {
        var changed = new List<string?>();
        item.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        return changed;
    }

    private static XElement Panel() => Load("MainWindow.xaml").Descendants().Single(e => (string?)e.Attribute(X + "Name") == "DetailPanel");

    private static XDocument Load(params string[] path)
    {
        var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "DSOptimizer.sln")))
        {
            directory = directory.Parent;
        }

        return XDocument.Load(Path.Combine(new[] { directory.FullName, "src", "DSOptimizer.App" }.Concat(path).ToArray()));
    }
}
