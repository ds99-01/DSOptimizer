using System;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using Xunit;

namespace DSOptimizer.Tests.Unit.Gui;

public class ItemFactsTests
{
    private static TweakDefinition Item(TweakKind kind = TweakKind.Tweak) => new()
    {
        Id = "test.item",
        Category = "test",
        Kind = kind,
        Title = "Tytuł",
        Summary = "Opis.",
        Risk = RiskLevel.Safe,
        Scope = TweakScope.Machine,
    };

    private static string Line(TweakDefinition item, bool selected = false, bool toUndo = false, DetectionState? state = DetectionState.NotApplied, RebootPendingKind? pending = null)
        => ItemFacts.PanelLine(item, selected, toUndo, state, pending);

    [Theory]
    [InlineData(true, RiskLevel.Caution, "Sugerowane · Ostrożnie", "Suggested · Caution")]
    [InlineData(true, RiskLevel.Safe, "Sugerowane", "Suggested")]
    [InlineData(false, RiskLevel.Experimental, "Eksperymentalne", "Experimental")]
    [InlineData(false, RiskLevel.Caution, "Ostrożnie", "Caution")]
    [InlineData(false, RiskLevel.Safe, "", "")]
    public void RowWords_OnlyNonDefault(bool suggested, RiskLevel risk, string polish, string english)
    {
        Assert.Equal(polish, ItemFacts.RowWords(suggested, risk));
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal(english, ItemFacts.RowWords(suggested, risk));
        }
    }

    [Fact]
    public void PanelLine_DefaultItem_IsEmpty()
    {
        Assert.Equal(string.Empty, Line(Item()));
        Assert.Equal(string.Empty, Line(Item(), state: null));
    }

    [Fact]
    public void PanelLine_NeverMentionsRisk()
        => Assert.Equal(string.Empty, Line(Item() with { Risk = RiskLevel.Experimental }));

    [Theory]
    [InlineData(DetectionState.Applied, "Zastosowane")]
    [InlineData(DetectionState.Partial, "Częściowo")]
    [InlineData(DetectionState.NotSupported, "Nieobsługiwane w tym systemie")]
    [InlineData(DetectionState.Unknown, "Nieznany (błąd detekcji)")]
    public void PanelLine_StateOtherThanNotApplied_IsShown(DetectionState state, string expected)
        => Assert.Equal(expected, Line(Item(), state: state));

    [Theory]
    [InlineData(true, false, "Zaznaczona")]
    [InlineData(true, true, "Zaznaczona do cofnięcia")]
    [InlineData(false, true, "")]
    public void PanelLine_Selection(bool selected, bool toUndo, string expected)
        => Assert.Equal(expected, Line(Item(), selected, toUndo));

    [Fact]
    public void PanelLine_Restart_OnlyWhenRequired()
        => Assert.Equal("Wymaga restartu", Line(Item() with { RequiresReboot = true }));

    [Theory]
    [InlineData(EffectAfter.ExplorerRestart, "Efekt po restarcie Eksploratora")]
    [InlineData(EffectAfter.SignIn, "Efekt po ponownym zalogowaniu")]
    public void PanelLine_EffectAfter(EffectAfter effect, string expected)
        => Assert.Equal(expected, Line(Item() with { EffectAfter = effect }));

    [Fact]
    public void PanelLine_NoUndo_ForActionsAndIrreversibleTweaks_NotForPanels()
    {
        Assert.Equal("Bez cofania", Line(Item(TweakKind.Action), state: null));
        Assert.Equal("Bez cofania", Line(Item() with { Reversible = false }));
        Assert.Equal(string.Empty, Line(Item(TweakKind.Panel), state: null));
        Assert.Equal(string.Empty, Line(Item(TweakKind.Panel) with { Reversible = false }, state: null));
    }

    [Theory]
    [InlineData(RebootPendingKind.Applied, DetectionState.Applied, "Zastosowane · Czeka na restart")]
    [InlineData(RebootPendingKind.Applied, DetectionState.NotApplied, "Czeka na restart")]
    [InlineData(RebootPendingKind.Undone, DetectionState.Applied, "Cofnięta, czeka na restart")]
    public void PanelLine_PendingReboot_ReplacesRestartRequired(RebootPendingKind pending, DetectionState state, string expected)
        => Assert.Equal(expected, Line(Item() with { RequiresReboot = true }, state: state, pending: pending));

    /// <summary>Wiersz i panel stoją obok siebie, więc czekanie na restart nazywają tymi samymi słowami.</summary>
    [Theory]
    [InlineData(UiLanguage.Polish, "czeka na restart")]
    [InlineData(UiLanguage.English, "waiting for restart")]
    public void PendingReboot_RowAndPanelUseSameWords(UiLanguage language, string words)
    {
        using (L.Use(language))
        {
            foreach (var pending in new[] { RebootPendingKind.Applied, RebootPendingKind.Undone })
            {
                Assert.EndsWith(words + ".", GuiText.ItemRowSubtitle("X", pending), StringComparison.OrdinalIgnoreCase);
                Assert.EndsWith(words, Line(Item(), state: DetectionState.Applied, pending: pending), StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void PanelLine_JoinsParts_InBothLanguages()
    {
        var item = Item() with { RequiresReboot = true, Reversible = false };
        Assert.Equal("Zastosowane · Zaznaczona do cofnięcia · Wymaga restartu · Bez cofania", Line(item, true, true, DetectionState.Applied));
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Applied · Selected to undo · Requires a restart · Can't be undone", Line(item, true, true, DetectionState.Applied));
            Assert.Equal("Takes effect after File Explorer restarts", Line(Item() with { EffectAfter = EffectAfter.ExplorerRestart }));
            Assert.Equal("Takes effect after you sign in again", Line(Item() with { EffectAfter = EffectAfter.SignIn }));
        }
    }

    [Fact]
    public void Notes_EndWithOrganizationSentence()
    {
        var notes = new[] { "Pierwsza.", "Druga." };
        Assert.Empty(ItemFacts.Notes(Item()));
        Assert.Equal(notes, ItemFacts.Notes(Item() with { Notes = notes }));
        Assert.Equal(
            new[] { "Pierwsza.", "Druga.", "W Ustawieniach pojawi się napis, że niektórymi ustawieniami zarządza organizacja." },
            ItemFacts.Notes(Item() with { Notes = notes, OrganizationNotice = OrganizationNotice.Settings }));
        Assert.Equal(
            new[] { "Edge traktuje te ustawienia jako narzucone przez organizację i nie pozwala ich zmienić." },
            ItemFacts.Notes(Item() with { OrganizationNotice = OrganizationNotice.Edge }));
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal(
                new[] { "Settings will show a notice that some settings are managed by your organization." },
                ItemFacts.Notes(Item() with { OrganizationNotice = OrganizationNotice.Settings }));
            Assert.Equal(
                new[] { "Edge treats these settings as managed by your organization and won't let you change them." },
                ItemFacts.Notes(Item() with { OrganizationNotice = OrganizationNotice.Edge }));
        }
    }

    [Fact]
    public void Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ItemFacts.Notes(null!));
        Assert.Throws<ArgumentNullException>(() => Line(null!));
    }
}
