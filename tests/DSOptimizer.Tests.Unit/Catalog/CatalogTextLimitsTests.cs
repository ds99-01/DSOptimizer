using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using Xunit;

namespace DSOptimizer.Tests.Unit.Catalog;

/// <summary>
/// Limity i zakazy dla tekstów ustawień i akcji. Panel ma stąd tylko limity uwag, a reszta jego reguł jest w <see cref="CatalogCopyRulesTests"/>.
/// Każda reguła jest sprawdzona także na spreparowanej definicji, która ją łamie.
/// </summary>
public class CatalogTextLimitsTests
{
    private const RegexOptions Ci = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private const int MaxTextLength = 160;
    private const int MaxSentences = 2;
    private const int MaxWarningLength = 140;
    private const int MaxNotes = 2;

    /// <summary>
    /// Pozycje ryzykowne albo nieodwracalne, które mogą nie mieć żadnego ostrzeżenia: id i powód w jednym zdaniu. Utracone ostrzeżenie jest gorsze
    /// niż za długi tekst, więc nowy wpis wymaga decyzji, a nie poprawki testu.
    /// </summary>
    private static readonly Dictionary<string, string> NoWarningReasons = new(StringComparer.Ordinal)
    {
        ["privacy.lockscreen-spotlight"] = "Jedyne ostrzeżenie powtarzało tytuł: zamiast zdjęć dnia jest zwykły obraz.",
        ["privacy.edge-copilot"] = "Pierwsze ostrzeżenie powtarzało tytuł, a drugie (ustawienia narzucone przez organizację) jest w organizationNotice.",
        ["privacy.notepad-ai"] = "Jedyne ostrzeżenie powtarzało tytuł: funkcje AI Notatnika są niedostępne do cofnięcia.",
        ["net.ipv6-prefer-ipv4"] = "Jedyne ostrzeżenie mówiło o restarcie, który niesie pole requiresReboot, a Microsoft zaleca to ustawienie zamiast wyłączania IPv6 i cofnięcie przywraca poprzednią wartość.",
        ["ux.classic-context-menu"] = "Jedyne ostrzeżenie mówiło, kiedy zmiana będzie widoczna, co niesie pole effectAfter, a zmiana dotyczy tylko wyglądu menu i cofnięcie przywraca stan sprzed zmiany.",
        ["privacy.diagnostic-data-required"] = "To informacja, a nie szkoda: Microsoft nadal otrzymuje dane wymagane, a napis o organizacji niesie organizationNotice.",
        ["ux.game-dvr-policy"] = "Oba dotychczasowe zdania mówią tylko, że polityka może nie zadziałać i że może pojawić się napis o organizacji, więc zostają uwagami.",
    };

    /// <summary>Pozycje, które potrzebują więcej ostrzeżeń, niż pozwala limit: id i powód. Limit nigdy nie jest powodem usunięcia ostrzeżenia o szkodzie.</summary>
    private static readonly Dictionary<string, string> MoreWarningsReasons = new(StringComparer.Ordinal);

    /// <summary>
    /// Jedyne pozycje, których opis potwierdza napis o organizacji. W <c>ux.game-dvr-policy</c> napis jest tylko możliwy, więc zostaje uwagą.
    /// </summary>
    private static readonly Dictionary<string, OrganizationNotice> OrganizationNotices = new(StringComparer.Ordinal)
    {
        ["privacy.diagnostic-data-required"] = OrganizationNotice.Settings,
        ["privacy.feedback-notifications"] = OrganizationNotice.Settings,
        ["privacy.edge-shopping-recommendations"] = OrganizationNotice.Edge,
        ["privacy.edge-newtab-content"] = OrganizationNotice.Edge,
        ["privacy.edge-diagnostic-data"] = OrganizationNotice.Edge,
        ["privacy.edge-copilot"] = OrganizationNotice.Edge,
    };

    private static readonly LoadedCatalog Polish = CatalogLoader.Load(BuiltInCatalog.Sources);

    private static readonly TextRules PolishRules = new(
        SummaryWords: 20,
        WarningWords: 16,
        NoteWords: 14,
        DescriptionWords: 40,
        MentionsComputerRestart: new Regex(
            @"\b(?<!\b(?:Eksplorator|Edge)\p{L}*\s+(?:się\s+)?)(?:\p{L}*restar\p{L}*|reboot\p{L}*|ponown\p{L}*\s+uruch\p{L}*|uruch\p{L}*\s+ponown\p{L}*)\b"
            + @"(?!\s+(?:Eksplorator\p{L}*|Edge|przeglądark[ię]|usług[ię]?|program(?:u|ów)?|aplikacj[ię]|gr[yę])\b)"
            + @"|(?:restar|reboot|ponown\p{L}*\s+uruch|uruch\p{L}*\s+ponown).*komputer|komputer.*(?:restar|reboot|ponown\p{L}*\s+uruch|uruch\p{L}*\s+ponown)"
            + @"|uruch\p{L}*\s+komputer\p{L}*\s+ponown",
            Ci),
        MentionsExplorerRestartOrSignIn: new Regex(
            @"(?:restar|ponown\p{L}*\s+uruch|uruch\p{L}*\s+ponown).*(?:Eksplorator|explorer)|(?:Eksplorator|explorer).*(?:restar|ponown)"
            + @"|(?:za|wy|prze)logowani(?:u|e|a|em)\b|ponown\p{L}*\s+logowani|(?:za|wy|prze)logu(?:j|je|jesz)\b|(?:za|wy|prze)logować",
            Ci),
        MentionsOrganization: new Regex(@"(?:zarządza|narzuc).*organizacj|organizacj.*(?:zarządza|narzuc)", Ci),
        MentionsAccount: new Regex(@"\b(?:dotyczy|obejmuje)\b.*\bkont(?:a|o|ach)?\b|\b(?:dla|na)\s+(?:tego|tym|bieżącego|bieżącym|zalogowanego|zalogowanym|wszystkich|każdego|każdym)\s+kon[tc]", Ci));

    private static readonly TextRules EnglishRules = new(
        SummaryWords: 25,
        WarningWords: 20,
        NoteWords: 18,
        DescriptionWords: 50,
        MentionsComputerRestart: new Regex(
            @"(?<!\b(?:Explorer|Edge|browser|service|program|app|game)\s+)\b(?:restart(?:s|ed|ing)?|reboot(?:s|ed|ing)?)\b"
            + @"(?!\s+(?:the\s+|your\s+)?(?:(?:File\s+)?Explorer|Edge|browser|service|program|app|game)s?\b)"
            + @"|(?:restart|reboot).*\b(?:computer|PC)\b|\b(?:computer|PC)\b.*(?:restart|reboot)",
            Ci),
        MentionsExplorerRestartOrSignIn: new Regex(
            @"restart.*Explorer|Explorer.*restart"
            + @"|\b(?:sign|log)(?:s|ed|ging|ing|ged)?[\s-]+(?:back\s+)?(?:in|out|on|off)\b(?!\s+(?:user|account|screen|page)s?\b)",
            Ci),
        MentionsOrganization: new Regex(@"manag.*organi[sz]ation|organi[sz]ation.*manag", Ci),
        MentionsAccount: new Regex(@"\b(?:applies|affects|covers)\b.*\baccounts?\b|\b(?:for|on)\s+(?:(?:the|this)\s+(?:current\s+|signed-in\s+)?|all\s+|every\s+)accounts?\b", Ci));

    private sealed record TextRules(
        int SummaryWords,
        int WarningWords,
        int NoteWords,
        int DescriptionWords,
        Regex MentionsComputerRestart,
        Regex MentionsExplorerRestartOrSignIn,
        Regex MentionsOrganization,
        Regex MentionsAccount);

    /// <summary>Słowo = ciąg między odstępami, w którym jest litera albo cyfra (myślnik i cudzysłów same nie są słowem).</summary>
    private static int CountWords(string text)
        => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Count(part => part.Any(char.IsLetterOrDigit));

    /// <summary>Zdania, także ostatnie bez kropki na końcu.</summary>
    private static int CountSentences(string text)
    {
        var trimmed = text.TrimEnd();
        var unfinished = trimmed.Length > 0 && ".!?".IndexOf(trimmed[trimmed.Length - 1]) < 0;
        return CatalogCopyRulesTests.CountSentences(trimmed) + (unfinished ? 1 : 0);
    }

    private static bool Mentions(Regex pattern, string text)
        => Regex.Split(text, @"(?<=[.!?])\s+").Any(pattern.IsMatch);

    /// <summary>
    /// Zakazy, które łamie <paramref name="text"/>: mówi to samo, co panel i okno potwierdzenia dopisują z danych pozycji. Konto okno podaje przy każdym
    /// ustawieniu, resztę tylko przy pozycji z odpowiednim polem.
    /// </summary>
    internal static IReadOnlyList<string> RepeatsProgram(TweakDefinition item, string text, UiLanguage language)
    {
        var rules = RulesFor(language);
        var repeated = new List<string>();
        void Check(bool saidByProgram, Regex pattern, string rule)
        {
            if (saidByProgram && Mentions(pattern, text))
            {
                repeated.Add(rule);
            }
        }

        Check(item.RequiresReboot, rules.MentionsComputerRestart, "says-restart");
        Check(item.EffectAfter is not null, rules.MentionsExplorerRestartOrSignIn, "says-effect");
        Check(item.OrganizationNotice is not null, rules.MentionsOrganization, "says-organization");
        Check(item.Kind == TweakKind.Tweak, rules.MentionsAccount, "says-account");
        return repeated;
    }

    /// <summary>Złamane reguły: nazwa reguły i szczegół. Tekst jest w podanym języku. Panel: tylko limity uwag.</summary>
    private static List<(string Rule, string Detail)> Violations(TweakDefinition item, UiLanguage language)
    {
        var rules = RulesFor(language);
        var found = new List<(string Rule, string Detail)>();
        void Check(bool broken, string rule, string detail)
        {
            if (broken)
            {
                found.Add((rule, $"{item.Id}: {rule}: {detail}"));
            }
        }

        void CheckWords(string field, string text, int min, int max)
            => Check(CountWords(text) < min || CountWords(text) > max, field + "-words", $"{CountWords(text)} słów (dozwolone {min}–{max}): „{text}”");

        Check(item.Notes.Count > MaxNotes, "notes-count", $"{item.Notes.Count} uwag (limit {MaxNotes})");
        foreach (var note in item.Notes)
        {
            CheckWords("note", note, 1, rules.NoteWords);
        }

        if (item.Kind == TweakKind.Panel)
        {
            return found;
        }

        CheckWords("summary", item.Summary, 1, rules.SummaryWords);
        Check(item.Summary.Length > MaxTextLength, "summary-length", $"{item.Summary.Length} znaków (limit {MaxTextLength})");
        Check(
            language == UiLanguage.Polish && CountSentences(item.Summary) > MaxSentences,
            "summary-sentences",
            $"więcej niż {MaxSentences} zdania: „{item.Summary}”");

        var maxWarnings = item.Risk == RiskLevel.Safe && item.Kind == TweakKind.Tweak ? 1 : 2;
        Check(
            item.Warnings.Count > maxWarnings && !MoreWarningsReasons.ContainsKey(item.Id),
            "warnings-count",
            $"{item.Warnings.Count} ostrzeżeń (limit {maxWarnings}); ostrzeżenia o szkodzie nie usuwaj, tylko zgłoś wyjątek");
        foreach (var warning in item.Warnings)
        {
            CheckWords("warning", warning, 1, rules.WarningWords);
            Check(warning.Length > MaxWarningLength, "warning-length", $"{warning.Length} znaków (limit {MaxWarningLength}): „{warning}”");
        }

        CheckWords("description", item.Description, 0, rules.DescriptionWords);

        foreach (var text in item.Warnings.Concat(item.Notes).Prepend(item.Summary))
        {
            // Opis może nazwać zasięg zmiany („na wszystkich kontach”), gdy to część jej skutku; ostrzeżenie i uwaga nie.
            foreach (var rule in RepeatsProgram(item, text, language).Where(rule => rule != "says-account" || !ReferenceEquals(text, item.Summary)))
            {
                Check(true, rule, $"to samo program dopisuje z danych pozycji: „{text}”");
            }
        }

        // Bezpiecznik: pozycja ryzykowna albo nieodwracalna nie może zostać bez ostrzeżenia. Pusty tekst się nie liczy.
        Check(
            (item.Risk != RiskLevel.Safe || !item.Reversible)
                && !item.Warnings.Any(warning => CountWords(warning) > 0)
                && !NoWarningReasons.ContainsKey(item.Id),
            "warning-missing",
            "ryzyko inne niż „bezpieczne” albo brak cofania, a nie ma żadnego ostrzeżenia");
        return found;
    }

    private static TextRules RulesFor(UiLanguage language) => language == UiLanguage.Polish ? PolishRules : EnglishRules;

    [Theory]
    [InlineData(UiLanguage.Polish)]
    [InlineData(UiLanguage.English)]
    public void BuiltInItems_FollowRules(UiLanguage language)
    {
        LoadedCatalog catalog;
        using (L.Use(language))
        {
            catalog = CatalogTranslation.Translate(Polish);
        }

        Assert.Equal(66, catalog.Definitions.Count(item => item.Kind != TweakKind.Panel));
        var violations = catalog.Definitions.SelectMany(item => Violations(item, language)).Select(v => v.Detail).ToList();
        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    /// <summary>Napis z listy ma być w danych, a pozycja spoza listy go nie obiecuje. null = dobrze.</summary>
    private static string? WrongOrganizationNotice(TweakDefinition item)
    {
        var expected = OrganizationNotices.TryGetValue(item.Id, out var notice) ? notice : (OrganizationNotice?)null;
        return item.OrganizationNotice == expected
            ? null
            : $"{item.Id}: organizationNotice = {item.OrganizationNotice?.ToString() ?? "brak"}, ma być {expected?.ToString() ?? "brak"}";
    }

    [Fact]
    public void BuiltInItems_HaveConfirmedOrganizationNotice()
    {
        var wrong = Polish.Definitions.Select(WrongOrganizationNotice).OfType<string>().ToList();
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
        Assert.All(OrganizationNotices.Keys, id => Assert.Single(Polish.Definitions, d => d.Id == id));
    }

    [Fact]
    public void Exceptions_NameExistingItems_AndHaveReason()
    {
        var ids = Polish.Definitions.Where(d => d.Kind != TweakKind.Panel).Select(d => d.Id).ToList();
        Assert.All(NoWarningReasons.Concat(MoreWarningsReasons), pair =>
        {
            Assert.Contains(pair.Key, ids);
            Assert.True(CountWords(pair.Value) >= 3 && CountSentences(pair.Value) == 1, $"{pair.Key}: powód ma być jednym zdaniem");
        });
    }

    // Spreparowane definicje: każda reguła musi umieć paść.

    private static TweakDefinition Item() => new()
    {
        Id = "test.item",
        Category = "test",
        Kind = TweakKind.Tweak,
        Title = "Tytuł",
        Summary = "Krótki opis.",
        Risk = RiskLevel.Safe,
        Scope = TweakScope.Machine,
    };

    private static string Words(int count) => string.Join(" ", Enumerable.Repeat("aa", count));

    private static string[] Broken(TweakDefinition item, UiLanguage language = UiLanguage.Polish)
        => Violations(item, language).Select(v => v.Rule).ToArray();

    [Theory]
    [InlineData("Zwalnia miejsce – usuwa 3 pliki.", 5)]
    [InlineData("„Zatrzymaj” działa  /  czeka\n", 3)]
    [InlineData("– „” …", 0)]
    [InlineData("", 0)]
    public void CountWords_NeedsLetterOrDigit(string text, int expected) => Assert.Equal(expected, CountWords(text));

    [Theory]
    [InlineData(UiLanguage.Polish, 20)]
    [InlineData(UiLanguage.English, 25)]
    public void Summary_Words(UiLanguage language, int max)
    {
        Assert.Empty(Broken(Item() with { Summary = Words(max) }, language));
        Assert.Equal(new[] { "summary-words" }, Broken(Item() with { Summary = Words(max + 1) }, language));
        Assert.Equal(new[] { "summary-words" }, Broken(Item() with { Summary = " " }, language));
    }

    [Theory]
    [InlineData(UiLanguage.Polish)]
    [InlineData(UiLanguage.English)]
    public void Summary_Length(UiLanguage language)
    {
        Assert.Empty(Broken(Item() with { Summary = new string('a', 160) }, language));
        Assert.Equal(new[] { "summary-length" }, Broken(Item() with { Summary = new string('a', 161) }, language));
    }

    [Theory]
    [InlineData("Jedno. Drugie.", false)]
    [InlineData("Jedno, np. to. Drugie", false)]
    [InlineData("Jedno. Drugie. Trzecie.", true)]
    [InlineData("Jedno. Drugie. Trzecie bez kropki", true)]
    public void Summary_Sentences(string summary, bool broken)
        => Assert.Equal(broken ? new[] { "summary-sentences" } : Array.Empty<string>(), Broken(Item() with { Summary = summary }));

    [Theory]
    [InlineData(TweakKind.Tweak, RiskLevel.Safe, 1)]
    [InlineData(TweakKind.Tweak, RiskLevel.Caution, 2)]
    [InlineData(TweakKind.Tweak, RiskLevel.Experimental, 2)]
    [InlineData(TweakKind.Action, RiskLevel.Safe, 2)]
    [InlineData(TweakKind.Action, RiskLevel.Caution, 2)]
    public void Warnings_Count(TweakKind kind, RiskLevel risk, int max)
    {
        var item = Item() with { Kind = kind, Risk = risk };
        Assert.Empty(Broken(item with { Warnings = Enumerable.Repeat("Uwaga.", max).ToArray() }));
        Assert.Equal(new[] { "warnings-count" }, Broken(item with { Warnings = Enumerable.Repeat("Uwaga.", max + 1).ToArray() }));
    }

    [Theory]
    [InlineData(UiLanguage.Polish, 16)]
    [InlineData(UiLanguage.English, 20)]
    public void Warning_WordsAndLength(UiLanguage language, int max)
    {
        Assert.Empty(Broken(Item() with { Warnings = new[] { Words(max) } }, language));
        Assert.Equal(new[] { "warning-words" }, Broken(Item() with { Warnings = new[] { Words(max + 1) } }, language));
        Assert.Equal(new[] { "warning-words" }, Broken(Item() with { Warnings = new[] { " " } }, language));
        Assert.Empty(Broken(Item() with { Warnings = new[] { new string('a', 140) } }, language));
        Assert.Equal(new[] { "warning-length" }, Broken(Item() with { Warnings = new[] { new string('a', 141) } }, language));
    }

    [Theory]
    [InlineData(UiLanguage.Polish, 14)]
    [InlineData(UiLanguage.English, 18)]
    public void Notes_CountAndWords(UiLanguage language, int max)
    {
        Assert.Empty(Broken(Item() with { Notes = new[] { Words(max), "Druga." } }, language));
        Assert.Equal(new[] { "notes-count" }, Broken(Item() with { Notes = new[] { "Raz.", "Dwa.", "Trzy." } }, language));
        Assert.Equal(new[] { "note-words" }, Broken(Item() with { Notes = new[] { "Raz.", Words(max + 1) } }, language));
        Assert.Equal(new[] { "note-words" }, Broken(Item() with { Notes = new[] { string.Empty } }, language));
    }

    [Fact]
    public void Panel_HasOnlyNoteLimits()
    {
        var item = Item() with { Kind = TweakKind.Panel, Summary = Words(30), Risk = RiskLevel.Caution };
        Assert.Empty(Broken(item));
        Assert.Equal(new[] { "notes-count" }, Broken(item with { Notes = new[] { "Raz.", "Dwa.", "Trzy." } }));
        Assert.Equal(new[] { "note-words" }, Broken(item with { Notes = new[] { Words(15) } }));
    }

    [Theory]
    [InlineData("privacy.edge-copilot", null, false)]
    [InlineData("privacy.edge-copilot", OrganizationNotice.Settings, false)]
    [InlineData("privacy.edge-copilot", OrganizationNotice.Edge, true)]
    [InlineData("privacy.feedback-notifications", null, false)]
    [InlineData("privacy.feedback-notifications", OrganizationNotice.Edge, false)]
    [InlineData("privacy.feedback-notifications", OrganizationNotice.Settings, true)]
    [InlineData("ux.game-dvr-policy", OrganizationNotice.Settings, false)]
    [InlineData("ux.game-dvr-policy", null, true)]
    public void OrganizationNotice_MatchesConfirmedList(string id, OrganizationNotice? notice, bool correct)
    {
        var item = Item() with { Id = id, OrganizationNotice = notice };
        Assert.Equal(correct, WrongOrganizationNotice(item) is null);
    }

    [Theory]
    [InlineData(UiLanguage.Polish, 40)]
    [InlineData(UiLanguage.English, 50)]
    public void Description_Words(UiLanguage language, int max)
    {
        Assert.Empty(Broken(Item() with { Description = string.Empty }, language));
        Assert.Empty(Broken(Item() with { Description = Words(max) }, language));
        Assert.Equal(new[] { "description-words" }, Broken(Item() with { Description = Words(max + 1) }, language));
    }

    /// <summary>Zdanie łamie zakaz w każdym z trzech pól, a bez pola danych jest dozwolone.</summary>
    private static void AssertBan(string rule, bool banned, string text, UiLanguage language, Func<TweakDefinition, TweakDefinition> withData)
    {
        var fields = new Func<TweakDefinition, TweakDefinition>[]
        {
            item => item with { Summary = text },
            item => item with { Warnings = new[] { text } },
            item => item with { Notes = new[] { "Pierwsza.", text } },
        };
        Assert.All(fields, field =>
        {
            Assert.Empty(Broken(field(Item()), language));
            Assert.Equal(banned ? new[] { rule } : Array.Empty<string>(), Broken(withData(field(Item())), language));
        });
    }

    [Theory]
    [InlineData(UiLanguage.Polish, "Wymaga restartu komputera.", true)]
    [InlineData(UiLanguage.Polish, "Działa po restarcie.", true)]
    [InlineData(UiLanguage.Polish, "Zadziała po ponownym uruchomieniu komputera.", true)]
    [InlineData(UiLanguage.Polish, "Potem uruchom ponownie komputer.", true)]
    [InlineData(UiLanguage.Polish, "Uruchom komputer ponownie.", true)]
    [InlineData(UiLanguage.Polish, "Trzeba zrestartować Windows.", true)]
    [InlineData(UiLanguage.Polish, "Pierwsze zdanie. Po restarcie programy działają.", true)]
    [InlineData(UiLanguage.Polish, "Po restarcie Eksploratora albo komputera.", true)]
    [InlineData(UiLanguage.Polish, "Widać po restarcie Eksploratora.", false)]
    [InlineData(UiLanguage.Polish, "Widać po ponownym uruchomieniu Edge.", false)]
    [InlineData(UiLanguage.Polish, "Usługa uruchamia się ze startem komputera.", false)]
    [InlineData(UiLanguage.English, "Requires a computer restart.", true)]
    [InlineData(UiLanguage.English, "Works after a restart.", true)]
    [InlineData(UiLanguage.English, "Reboot to finish.", true)]
    [InlineData(UiLanguage.English, "Takes effect after the computer restarts.", true)]
    [InlineData(UiLanguage.English, "Restart File Explorer or the computer.", true)]
    [InlineData(UiLanguage.English, "Visible after File Explorer restarts.", false)]
    [InlineData(UiLanguage.English, "Visible after you restart Edge.", false)]
    [InlineData(UiLanguage.English, "The service starts with the computer.", false)]
    public void RequiresReboot_BansRestart(UiLanguage language, string text, bool banned)
        => AssertBan("says-restart", banned, text, language, item => item with { RequiresReboot = true });

    [Theory]
    [InlineData(UiLanguage.Polish, "Przycisk zniknie po ponownym zalogowaniu.", true)]
    [InlineData(UiLanguage.Polish, "Wyloguj się i wróć.", true)]
    [InlineData(UiLanguage.Polish, "Widać dopiero po ponownym logowaniu.", true)]
    [InlineData(UiLanguage.Polish, "Zmiana po restarcie Eksploratora.", true)]
    [InlineData(UiLanguage.Polish, "Po ponownym uruchomieniu Eksploratora sekcja znika.", true)]
    [InlineData(UiLanguage.Polish, "Eksplorator trzeba zrestartować.", true)]
    [InlineData(UiLanguage.Polish, "Zmienia menu zalogowanego konta.", false)]
    [InlineData(UiLanguage.Polish, "Menu w Eksploratorze jest krótsze.", false)]
    [InlineData(UiLanguage.English, "Works after you sign in again.", true)]
    [InlineData(UiLanguage.English, "Sign out to see it.", true)]
    [InlineData(UiLanguage.English, "Visible after signing back in.", true)]
    [InlineData(UiLanguage.English, "Changes after you restart File Explorer.", true)]
    [InlineData(UiLanguage.English, "Changes after File Explorer restarts.", true)]
    [InlineData(UiLanguage.English, "Changes the signed-in account's menu.", false)]
    [InlineData(UiLanguage.English, "The menu in File Explorer is shorter.", false)]
    public void EffectAfter_BansSignInAndExplorerRestart(UiLanguage language, string text, bool banned)
    {
        AssertBan("says-effect", banned, text, language, item => item with { EffectAfter = EffectAfter.ExplorerRestart });
        AssertBan("says-effect", banned, text, language, item => item with { EffectAfter = EffectAfter.SignIn });
    }

    [Theory]
    [InlineData(UiLanguage.Polish, "Niektórymi ustawieniami zarządza organizacja.", true)]
    [InlineData(UiLanguage.Polish, "Edge pokaże, że zarządza nimi organizacja.", true)]
    [InlineData(UiLanguage.Polish, "Ustawienia narzucone przez organizację.", true)]
    [InlineData(UiLanguage.Polish, "Zarządzanie energią bez zmian.", false)]
    [InlineData(UiLanguage.English, "Some settings are managed by your organization.", true)]
    [InlineData(UiLanguage.English, "Your organisation manages these settings.", true)]
    [InlineData(UiLanguage.English, "Password manager keeps working.", false)]
    public void OrganizationNotice_BansOrganization(UiLanguage language, string text, bool banned)
    {
        AssertBan("says-organization", banned, text, language, item => item with { OrganizationNotice = OrganizationNotice.Settings });
        AssertBan("says-organization", banned, text, language, item => item with { OrganizationNotice = OrganizationNotice.Edge });
    }

    /// <summary>Konto okno podaje przy każdym ustawieniu, więc zakaz nie zależy od pola. Akcja i konto w innej roli są dozwolone.</summary>
    [Theory]
    [InlineData(UiLanguage.Polish, "Dotyczy bieżącego konta.", true)]
    [InlineData(UiLanguage.Polish, "Zmiana dotyczy tylko zalogowanego konta.", true)]
    [InlineData(UiLanguage.Polish, "Przycisk znika dla wszystkich kont.", true)]
    [InlineData(UiLanguage.Polish, "Przycisk znika na wszystkich kontach.", true)]
    [InlineData(UiLanguage.Polish, "W Edge zalogowanym kontem Microsoft zmiana może nie zadziałać.", false)]
    [InlineData(UiLanguage.Polish, "Inne konta mogą stracić dostęp do plików.", false)]
    [InlineData(UiLanguage.English, "Applies to the current account.", true)]
    [InlineData(UiLanguage.English, "The button disappears for all accounts.", true)]
    [InlineData(UiLanguage.English, "Only for the signed-in account.", true)]
    [InlineData(UiLanguage.English, "If Edge is signed in with a Microsoft account, the change may not work.", false)]
    [InlineData(UiLanguage.English, "Other accounts can lose access to the files.", false)]
    public void Tweak_BansAccountScope(UiLanguage language, string text, bool banned)
    {
        Assert.Equal(banned ? new[] { "says-account" } : Array.Empty<string>(), Broken(Item() with { Notes = new[] { text } }, language));
        Assert.Equal(banned ? new[] { "says-account" } : Array.Empty<string>(), Broken(Item() with { Warnings = new[] { text } }, language));
        Assert.Empty(Broken(Item() with { Summary = text }, language));
        Assert.Empty(Broken(Item() with { Kind = TweakKind.Action, Notes = new[] { text } }, language));
    }

    [Theory]
    [InlineData(TweakKind.Tweak, RiskLevel.Caution, true, true)]
    [InlineData(TweakKind.Tweak, RiskLevel.Experimental, true, true)]
    [InlineData(TweakKind.Tweak, RiskLevel.Safe, false, true)]
    [InlineData(TweakKind.Action, RiskLevel.Caution, true, true)]
    [InlineData(TweakKind.Action, RiskLevel.Experimental, true, true)]
    [InlineData(TweakKind.Tweak, RiskLevel.Safe, true, false)]
    [InlineData(TweakKind.Action, RiskLevel.Safe, true, false)]
    public void RiskyOrIrreversible_NeedsWarning(TweakKind kind, RiskLevel risk, bool reversible, bool needed)
    {
        var item = Item() with { Kind = kind, Risk = risk, Reversible = reversible, Notes = new[] { "Uwaga nie zastępuje ostrzeżenia." } };
        Assert.Equal(needed ? new[] { "warning-missing" } : Array.Empty<string>(), Broken(item));
        Assert.Equal(needed, Broken(item with { Warnings = new[] { " " } }).Contains("warning-missing"));
        Assert.Empty(Broken(item with { Warnings = new[] { "Dane przepadną." } }));
    }

    [Fact]
    public void NoWarningException_WorksOnlyForListedId()
    {
        Assert.Empty(Broken(Item() with { Id = "privacy.notepad-ai", Risk = RiskLevel.Caution }));
        Assert.Equal(new[] { "warning-missing" }, Broken(Item() with { Id = "privacy.notepad", Risk = RiskLevel.Caution }));
    }
}
