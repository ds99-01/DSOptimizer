using System;
using System.Collections.Generic;
using System.Linq;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Apps;
using DSOptimizer.Core.Autostart;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using Xunit;

namespace DSOptimizer.Tests.Unit.Catalog;

/// <summary>
/// Brzmienia zweryfikowane na kodzie i na systemie: opis ma mówić dokładnie to, co robi program. Każdy wiersz to polski i angielski
/// tekst słowo w słowo; pole <c>warning</c> = jedno z ostrzeżeń, <c>note</c> = jedna z uwag, <c>summary</c> = cały summary, <c>description</c> = fragment opisu technicznego.
/// </summary>
public partial class CatalogWordingTests
{
    private static readonly LoadedCatalog Polish = CatalogLoader.Load(BuiltInCatalog.Sources);

    /// <summary>Wiersze każdej kategorii są w osobnym pliku <c>CatalogWordingTests.&lt;Kategoria&gt;.cs</c>.</summary>
    public static IEnumerable<object[]> Rows()
        => PrivacyRows()
            .Concat(PerfRows())
            .Concat(DiskRows())
            .Concat(SecRows())
            .Concat(UxRows())
            .Concat(RepairRows())
            .Concat(NetRows())
            .Concat(ToolsRows())
            .Concat(PanelsRows());

    [Theory]
    [MemberData(nameof(Rows))]
    public void Wording_MatchesVerifiedFacts(string id, string field, string polish, string english)
    {
        var pl = Polish.Definitions.Single(d => d.Id == id);
        TweakDefinition en;
        using (L.Use(UiLanguage.English))
        {
            en = CatalogTranslation.Translate(Polish).Definitions.Single(d => d.Id == id);
        }

        AssertField(pl, field, polish);
        AssertField(en, field, english);
    }

    [Theory]
    [InlineData("Rozszerzenie wideo HEVC: bez niego część filmów się nie odtworzy.", "HEVC Video Extensions: without them, some videos won't play.")]
    [InlineData("Rozszerzenie obrazów HEIF: bez niego zdjęcia HEIC/HEIF się nie otworzą.", "HEIF Image Extension: without it, HEIC/HEIF photos won't open.")]
    [InlineData("Rozszerzenie obrazów RAW: bez niego pliki RAW z aparatów się nie otworzą.", "Raw Image Extension: without it, RAW files from cameras won't open.")]
    public void CodecReasons_AreHonest(string polish, string english)
    {
        var pl = AppsBloatCatalog.Load(BuiltInCatalog.AppsBloatSource.Json);
        AppsBloatCatalog en;
        using (L.Use(UiLanguage.English))
        {
            en = AppsBloatCatalog.Load(BuiltInCatalog.AppsBloatSource.Json);
        }

        var entry = Assert.Single(pl.Protected, p => p.Reason == polish);
        Assert.Equal(english, en.Protected.Single(p => p.Id == entry.Id).Reason);
    }

    [Theory]
    [InlineData(
        "ea-app",
        "Aplikacja EA uruchamiana po zalogowaniu; po wyłączeniu gry są dostępne po ręcznym otwarciu. Wyłączenie autostartu nie zatrzymuje usługi EA w tle.",
        "The EA app, started at sign-in; when disabled, games are available once you open it. Turning off startup doesn't stop the EA background service.")]
    [InlineData(
        "security-health",
        "Ikona Zabezpieczeń Windows w zasobniku i powiadomienia o ochronie. Bez niej ochrona działa dalej, ale łatwiej przeoczyć alert.",
        "The Windows Security icon in the notification area and protection notifications. Protection keeps running without it, but alerts are easier to miss.")]
    public void AutostartKnownSummaries_AreHonest(string id, string polish, string english)
    {
        var pl = AutostartKnownCatalog.Load(BuiltInCatalog.AutostartKnownSource.Json);
        AutostartKnownCatalog en;
        using (L.Use(UiLanguage.English))
        {
            en = AutostartKnownCatalog.Load(BuiltInCatalog.AutostartKnownSource.Json);
        }

        Assert.Equal(polish, pl.Entries.Single(e => e.Id == id).Summary);
        Assert.Equal(english, en.Entries.Single(e => e.Id == id).Summary);
    }

    private static void AssertField(TweakDefinition definition, string field, string expected)
    {
        switch (field)
        {
            case "warning":
                Assert.Contains(expected, definition.Warnings);
                break;
            case "note":
                Assert.Contains(expected, definition.Notes);
                break;
            case "summary":
                Assert.Equal(expected, definition.Summary);
                break;
            case "description":
                Assert.Contains(expected, definition.Description, StringComparison.Ordinal);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(field), field, "nieznane pole");
        }
    }
}
