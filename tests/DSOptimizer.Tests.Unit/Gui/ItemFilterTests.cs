using System.Collections.Generic;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Unit.Catalog;
using Xunit;

namespace DSOptimizer.Tests.Unit.Gui;

public class ItemFilterTests
{
    private static TweakDefinition Item(
        RiskLevel risk = RiskLevel.Safe,
        TweakKind kind = TweakKind.Tweak,
        string id = "disk.hibernate",
        string title = "Wyłącz hibernację") => new()
    {
        Id = id,
        Category = "disk",
        Kind = kind,
        Title = title,
        Summary = "Zwalnia miejsce na dysku C:.",
        Description = "powercfg /h off (0x20)",
        Risk = risk,
        Scope = TweakScope.Machine,
    };

    [Fact]
    public void MatchesQuery_SearchesGroupName()
    {
        Assert.True(ItemFilter.MatchesQuery(Item() with { Category = "privacy", Group = "telemetry" }, "diagnostyka"));
        Assert.False(ItemFilter.MatchesQuery(Item() with { Category = "privacy" }, "diagnostyka"));
    }

    [Theory]
    [InlineData("wylacz")]
    [InlineData("HIBERNACJE")]
    [InlineData("lacz")]
    public void MatchesQuery_AsciiQuery_FindsPolishTitle(string query)
        => Assert.True(ItemFilter.MatchesQuery(Item(), query));

    [Theory]
    [InlineData("miejsce", true)]
    [InlineData("powercfg", true)]
    [InlineData("rejestr", false)]
    public void MatchesQuery_SearchesSummaryAndDescription(string query, bool expected)
        => Assert.Equal(expected, ItemFilter.MatchesQuery(Item(), query));

    [Theory]
    [InlineData("poczekaj", true)]
    [InlineData("SOFTWARE\\Policies", true)]
    [InlineData("AllowTelemetry", true)]
    [InlineData("disk.hibernate", true)]
    [InlineData("DiagTrack", false)]
    [InlineData("sprzed zmiany", false)]
    public void MatchesQuery_SearchesNotesAndTechnicalDetails(string query, bool expected)
    {
        var item = Item() with
        {
            Notes = new[] { "Poczekaj chwilę." },
            Description = string.Empty,
            Registry = new[] { new RegistryEntry { Path = @"HKLM\SOFTWARE\Policies\X", Name = "AllowTelemetry", Value = RegValue.FromDWord(1) } },
        };
        Assert.Equal(expected, ItemFilter.MatchesQuery(item, query));
    }

    [Theory]
    [InlineData("wylacz dysku", true)]
    [InlineData("wylacz siec", false)]
    public void MatchesQuery_AllWordsMustMatch(string query, bool expected)
        => Assert.Equal(expected, ItemFilter.MatchesQuery(Item(), query));

    [Theory]
    [InlineData("c:", true)]
    [InlineData("(0x20)", true)]
    [InlineData("*", false)]
    [InlineData("[", false)]
    public void MatchesQuery_SpecialCharacters_PlainContains(string query, bool expected)
        => Assert.Equal(expected, ItemFilter.MatchesQuery(Item(), query));

    [Fact]
    public void MatchesQuery_VeryLongQuery_NoMatchNoException()
        => Assert.False(ItemFilter.MatchesQuery(Item(), new string('x', 500)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MatchesQuery_WhitespaceOnly_MatchesAll(string? query)
        => Assert.True(ItemFilter.MatchesQuery(Item(), query));

    [Theory]
    [InlineData(RiskFilter.All, true, true, true)]
    [InlineData(RiskFilter.NoExperimental, true, true, false)]
    [InlineData(RiskFilter.SafeOnly, true, false, false)]
    public void PassesRisk_MatrixByFilter(RiskFilter filter, bool safe, bool caution, bool experimental)
    {
        Assert.Equal(safe, ItemFilter.PassesRisk(Item(RiskLevel.Safe), DetectionState.NotApplied, filter));
        Assert.Equal(caution, ItemFilter.PassesRisk(Item(RiskLevel.Caution), DetectionState.NotApplied, filter));
        Assert.Equal(experimental, ItemFilter.PassesRisk(Item(RiskLevel.Experimental), DetectionState.NotApplied, filter));
    }

    [Fact]
    public void PassesRisk_HiddenRiskButAppliedOrPartial_Passes()
    {
        var item = Item(RiskLevel.Experimental);
        Assert.True(ItemFilter.PassesRisk(item, DetectionState.Applied, RiskFilter.SafeOnly));
        Assert.True(ItemFilter.PassesRisk(item, DetectionState.Partial, RiskFilter.SafeOnly));
        Assert.False(ItemFilter.PassesRisk(item, DetectionState.Unknown, RiskFilter.SafeOnly));
        Assert.False(ItemFilter.PassesRisk(item, DetectionState.NotSupported, RiskFilter.SafeOnly));
        Assert.False(ItemFilter.PassesRisk(item, null, RiskFilter.SafeOnly));
        Assert.False(ItemFilter.PassesRisk(Item(RiskLevel.Experimental, TweakKind.Action), null, RiskFilter.SafeOnly));
        Assert.False(ItemFilter.PassesRisk(Item(RiskLevel.Experimental, TweakKind.Action), DetectionState.Applied, RiskFilter.SafeOnly));
    }

    [Fact]
    public void PassesRisk_UndefinedFilter_Throws()
        => Assert.Throws<System.ArgumentOutOfRangeException>(() => ItemFilter.PassesRisk(Item(), null, (RiskFilter)99));

    [Fact]
    public void IsVisible_CombinesQueryAndRisk()
    {
        var item = Item(RiskLevel.Experimental);
        Assert.True(ItemFilter.IsVisible(item, DetectionState.NotApplied, "wylacz", RiskFilter.All));
        Assert.False(ItemFilter.IsVisible(item, DetectionState.NotApplied, "wylacz", RiskFilter.SafeOnly));
        Assert.False(ItemFilter.IsVisible(item, DetectionState.NotApplied, "siec", RiskFilter.All));
    }

    [Theory] // (stan, NotApplied, Applied)
    [InlineData(null, true, false)]
    [InlineData(DetectionState.Applied, false, true)]
    [InlineData(DetectionState.NotApplied, true, false)]
    [InlineData(DetectionState.Partial, true, false)]
    [InlineData(DetectionState.Unknown, true, false)]
    [InlineData(DetectionState.NotSupported, false, false)]
    public void PassesShow_TweakMatrix(DetectionState? state, bool notApplied, bool applied)
    {
        Assert.Equal(notApplied, ItemFilter.PassesShow(Item(), state, ShowFilter.NotApplied));
        Assert.Equal(applied, ItemFilter.PassesShow(Item(), state, ShowFilter.Applied));
        Assert.True(ItemFilter.PassesShow(Item(), state, ShowFilter.All));
        Assert.True(ItemFilter.PassesShow(Item(), state, ShowFilter.Selected));
    }

    [Theory]
    [InlineData(TweakKind.Action)]
    [InlineData(TweakKind.Panel)]
    public void PassesShow_ActionAndPanel_OnlyAllAndSelected(TweakKind kind)
    {
        foreach (var state in new DetectionState?[] { null, DetectionState.Applied, DetectionState.NotApplied })
        {
            Assert.False(ItemFilter.PassesShow(Item(kind: kind), state, ShowFilter.NotApplied));
            Assert.False(ItemFilter.PassesShow(Item(kind: kind), state, ShowFilter.Applied));
            Assert.True(ItemFilter.PassesShow(Item(kind: kind), state, ShowFilter.All));
            Assert.True(ItemFilter.PassesShow(Item(kind: kind), state, ShowFilter.Selected));
        }
    }

    /// <summary>Przed pierwszą detekcją (stan nieznany) tweak jest „do zrobienia”, więc „Niezastosowane” go pokazuje.</summary>
    [Fact]
    public void PassesShow_NullState_CountsAsNotApplied()
    {
        Assert.True(ItemFilter.PassesShow(Item(), null, ShowFilter.NotApplied));
        Assert.True(ItemFilter.IsVisible(Item(), null, null, RiskFilter.All, ShowFilter.NotApplied));
        Assert.Equal(0, ItemFilter.CountHidden(new[] { Pair(Item(), null) }, null, RiskFilter.All, ShowFilter.NotApplied));
    }

    [Fact]
    public void PassesShow_UndefinedFilter_Throws()
        => Assert.Throws<System.ArgumentOutOfRangeException>(() => ItemFilter.PassesShow(Item(), null, (ShowFilter)99));

    [Fact]
    public void IsVisible_RequiresRiskAndShow()
    {
        Assert.False(ItemFilter.IsVisible(Item(RiskLevel.Caution), DetectionState.NotApplied, null, RiskFilter.SafeOnly, ShowFilter.NotApplied));
        Assert.True(ItemFilter.IsVisible(Item(RiskLevel.Caution), DetectionState.Applied, null, RiskFilter.SafeOnly, ShowFilter.Applied));
        Assert.False(ItemFilter.IsVisible(Item(), DetectionState.Applied, null, RiskFilter.All, ShowFilter.NotApplied));
        Assert.False(ItemFilter.IsVisible(Item(), DetectionState.NotApplied, "siec", RiskFilter.All, ShowFilter.NotApplied));
    }

    [Fact]
    public void CountHidden_CountsBothFilters()
    {
        var items = new[]
        {
            Pair(Item(id: "a"), DetectionState.Applied),
            Pair(Item(id: "b"), DetectionState.NotApplied),
            Pair(Item(kind: TweakKind.Action, id: "c"), null),
        };

        Assert.Equal(2, ItemFilter.CountHidden(items, null, RiskFilter.All, ShowFilter.NotApplied));
        Assert.Equal(2, ItemFilter.CountHidden(items, null, RiskFilter.All, ShowFilter.Applied));
        Assert.Equal(0, ItemFilter.CountHidden(items, null, RiskFilter.All, ShowFilter.Selected));
        Assert.Equal(0, ItemFilter.CountHidden(items, "zzz", RiskFilter.All, ShowFilter.NotApplied));
    }

    /// <summary>Wyjątek „zastosowane widoczne mimo filtra” liczy się tylko wtedy, gdy pozycja przechodzi też filtr „Pokaż”.</summary>
    [Fact]
    public void CountShownDespiteFilter_RespectsShow()
    {
        var items = new[]
        {
            Pair(Item(RiskLevel.Experimental, id: "a"), DetectionState.Applied),
            Pair(Item(RiskLevel.Experimental, id: "b"), DetectionState.Partial),
        };

        Assert.Equal(2, ItemFilter.CountShownDespiteFilter(items, null, RiskFilter.SafeOnly, ShowFilter.All));
        Assert.Equal(1, ItemFilter.CountShownDespiteFilter(items, null, RiskFilter.SafeOnly, ShowFilter.Applied));
        Assert.Equal(1, ItemFilter.CountShownDespiteFilter(items, null, RiskFilter.SafeOnly, ShowFilter.NotApplied));
    }

    private static KeyValuePair<TweakDefinition, DetectionState?> Pair(TweakDefinition d, DetectionState? s)
        => new(d, s);

    [Fact]
    public void CountHidden_SkipsAppliedExceptions()
    {
        var items = new[]
        {
            Pair(Item(RiskLevel.Experimental, id: "a"), DetectionState.NotApplied),
            Pair(Item(RiskLevel.Experimental, id: "b"), DetectionState.Partial),
            Pair(Item(RiskLevel.Experimental, id: "c"), DetectionState.NotApplied),
            Pair(Item(RiskLevel.Safe, id: "d"), DetectionState.NotApplied),
        };
        Assert.Equal(2, ItemFilter.CountHidden(items, null, RiskFilter.NoExperimental));
    }

    [Fact]
    public void CountHidden_AllHidden_ReturnsCategorySize()
    {
        var items = new[]
        {
            Pair(Item(RiskLevel.Experimental, id: "a"), DetectionState.NotApplied),
            Pair(Item(RiskLevel.Experimental, id: "b"), DetectionState.NotApplied),
            Pair(Item(RiskLevel.Experimental, id: "c"), DetectionState.NotApplied),
        };
        Assert.Equal(3, ItemFilter.CountHidden(items, string.Empty, RiskFilter.SafeOnly));
    }

    [Fact]
    public void CountHidden_RespectsQuery()
    {
        var items = new[]
        {
            Pair(Item(RiskLevel.Experimental, id: "a", title: "Alfa"), DetectionState.NotApplied),
            Pair(Item(RiskLevel.Experimental, id: "b", title: "Beta"), DetectionState.NotApplied),
            Pair(Item(RiskLevel.Experimental, id: "c", title: "Gamma"), DetectionState.NotApplied),
        };
        Assert.Equal(1, ItemFilter.CountHidden(items, "alfa", RiskFilter.SafeOnly));
    }

    [Fact]
    public void CountShownDespiteFilter_AppliedExperimental_SafeOnly_Counts1()
    {
        var items = new[]
        {
            Pair(Item(RiskLevel.Experimental, id: "a"), DetectionState.Applied),
            Pair(Item(RiskLevel.Experimental, id: "b"), DetectionState.NotApplied),
            Pair(Item(RiskLevel.Safe, id: "c"), DetectionState.Applied),
        };
        Assert.Equal(1, ItemFilter.CountShownDespiteFilter(items, null, RiskFilter.SafeOnly));
    }

    [Fact]
    public void CountShownDespiteFilter_All_Zero()
    {
        var items = new[]
        {
            Pair(Item(RiskLevel.Experimental, id: "a"), DetectionState.Applied),
            Pair(Item(RiskLevel.Experimental, id: "b"), DetectionState.Partial),
        };
        Assert.Equal(0, ItemFilter.CountShownDespiteFilter(items, null, RiskFilter.All));
    }

    [Fact]
    public void CountShownDespiteFilter_RespectsQuery()
    {
        var items = new[]
        {
            Pair(Item(RiskLevel.Experimental, id: "a", title: "Alfa"), DetectionState.Applied),
            Pair(Item(RiskLevel.Experimental, id: "b", title: "Beta"), DetectionState.Partial),
        };
        Assert.Equal(1, ItemFilter.CountShownDespiteFilter(items, "alfa", RiskFilter.SafeOnly));
    }

    [Fact]
    public void CountShownDespiteFilter_ActionNotCounted()
    {
        var items = new[]
        {
            Pair(Item(RiskLevel.Experimental, TweakKind.Action, id: "a"), DetectionState.Applied),
        };
        Assert.Equal(0, ItemFilter.CountShownDespiteFilter(items, null, RiskFilter.SafeOnly));
    }

    [Fact]
    public void Search_English_FindsByEnglishSummary()
    {
        var item = English(Item());

        Assert.True(ItemFilter.MatchesQuery(item, "space"));
        Assert.True(ItemFilter.MatchesQuery(item, "hibernation"));
    }

    [Fact]
    public void Search_English_PolishWordFindsNothing()
    {
        var item = English(Item());

        Assert.False(ItemFilter.MatchesQuery(item, "miejsce"));
        Assert.False(ItemFilter.MatchesQuery(item, "wylacz"));
    }

    private static TweakDefinition English(TweakDefinition item)
    {
        var table = CatalogTranslationTests.DataTable(
            ("Wyłącz hibernację", "Turn off hibernation"),
            ("Zwalnia miejsce na dysku C:.", "Frees up space on drive C:."));
        using (L.UseTable(table))
        using (L.Use(UiLanguage.English))
        {
            return CatalogTranslation.Translate(new LoadedCatalog(new[] { item }, "sha256:x")).Definitions[0];
        }
    }
}
