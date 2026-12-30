using System;
using System.Collections.Generic;
using System.Linq;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using Xunit;

namespace DSOptimizer.Tests.Unit.Catalog;

/// <summary>
/// Okno cofania pokazuje tylko ostrzeżenia wskazane w <c>undoWarnings</c>, więc nieoznaczone ostrzeżenie o cofaniu zniknęłoby z niego po cichu.
/// Reguła dotyczy ustawień, które da się cofnąć; akcje i panele okna cofania nie mają.
/// </summary>
public class CatalogUndoWarningsTests
{
    /// <summary>Wszystkie oznaczone ostrzeżenia. Nowy albo usunięty wpis to decyzja, co użytkownik ma przeczytać przed cofnięciem, a nie poprawka testu.</summary>
    private static readonly string[] Marked =
    {
        "privacy.inking-typing-improve 1",
        "privacy.spotlight 1",
        "repair.system-protection 1",
        "sec.take-ownership-menu 2",
    };

    /// <summary>Ostrzeżenia, które wspominają cofanie, a nie mówią o szkodzie po cofnięciu: „id numer” i powód.</summary>
    private static readonly Dictionary<string, string> NotAboutUndoHarm = new(StringComparer.Ordinal)
    {
        ["perf.vbs-hvci 2"] = "Zdanie mówi, kiedy cofanie jest dostępne, a nie co cofnięcie psuje.",
    };

    private static readonly LoadedCatalog Polish = CatalogLoader.Load(BuiltInCatalog.Sources);

    private static bool MentionsUndo(string warning, UiLanguage language)
        => (language == UiLanguage.English ? new[] { "Undo", "undo" } : new[] { "Cofnięci", "cofnięci", "Cofniesz", "cofniesz" })
            .Any(word => warning.IndexOf(word, StringComparison.Ordinal) >= 0);

    private static List<string> Unmarked(IEnumerable<TweakDefinition> definitions, UiLanguage language)
        => definitions
            .Where(item => item.Kind == TweakKind.Tweak && item.Reversible)
            .SelectMany(item => item.Warnings
                .Select((warning, index) => (Warning: warning, Number: index + 1))
                .Where(entry => MentionsUndo(entry.Warning, language) && !item.UndoWarnings.Contains(entry.Number))
                .Select(entry => item.Id + " " + entry.Number))
            .Where(key => !NotAboutUndoHarm.ContainsKey(key))
            .ToList();

    [Theory]
    [InlineData(UiLanguage.Polish)]
    [InlineData(UiLanguage.English)]
    public void EveryWarningAboutUndo_IsMarkedOrExplained(UiLanguage language)
    {
        using var _ = L.Use(language);
        var definitions = CatalogTranslation.Translate(Polish).Definitions;

        Assert.Empty(Unmarked(definitions, language));

        // Wyjątek i oznaczenie dotyczą istniejącego ostrzeżenia, które naprawdę wspomina cofanie: zmiana kolejności ostrzeżeń nie przejdzie po cichu.
        Assert.All(Marked.Concat(NotAboutUndoHarm.Keys), key =>
        {
            var parts = key.Split(' ');
            var item = Assert.Single(definitions, definition => definition.Id == parts[0]);
            Assert.True(MentionsUndo(item.Warnings[int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture) - 1], language), key);
        });
    }

    [Fact]
    public void MarkedWarnings_AreExactlyTheApprovedOnes()
        => Assert.Equal(
            Marked,
            Polish.Definitions.SelectMany(item => item.UndoWarnings.Select(number => item.Id + " " + number)).OrderBy(key => key, StringComparer.Ordinal));

    /// <summary>Dowód, że reguła pada: zdjęte oznaczenie wychodzi w obu językach.</summary>
    [Theory]
    [InlineData(UiLanguage.Polish)]
    [InlineData(UiLanguage.English)]
    public void RemovedMark_IsReported(UiLanguage language)
    {
        using var _ = L.Use(language);
        var stripped = CatalogTranslation.Translate(Polish).Definitions.Select(item => item with { UndoWarnings = Array.Empty<int>() });

        Assert.Equal(Marked, Unmarked(stripped, language).OrderBy(key => key, StringComparer.Ordinal));
    }
}
