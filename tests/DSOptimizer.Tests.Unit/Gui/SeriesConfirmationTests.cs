using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Abstractions;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Engine;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Unit.Catalog;
using DSOptimizer.Tests.Unit.Engine;
using DSOptimizer.Tests.Unit.Fakes;
using Xunit;

namespace DSOptimizer.Tests.Unit.Gui;

public class SeriesConfirmationTests
{
    private static GuiSession Session(EngineFixture f, params TweakDefinition[] definitions)
        => Session(f, new FakeSystemProtection(), definitions);

    private static GuiSession Session(EngineFixture f, ISystemProtectionReader? protection, params TweakDefinition[] definitions)
        => new(new LoadedCatalog(definitions, "sha256:test"), f.CreateServices(), protection);

    private static readonly IReadOnlyList<TweakDefinition> BuiltIn = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions;

    private static TweakDefinition[] Translated(params string[] ids)
        => ids.Select(id => CatalogTranslation.Translate(new LoadedCatalog(BuiltIn, "sha256:test")).Definitions.Single(tweak => tweak.Id == id)).ToArray();

    private static string Fact(SeriesConfirmation window, string name) => window.Facts.Single(fact => fact.Name == name).Value;

    private const string PointExpected = "Program spróbuje go utworzyć przed pierwszą zmianą";
    private const string PointWontBeCreated = "Nie powstanie – ochrona systemu jest wyłączona";
    private const string PointUnknown = "Tak, jeśli się uda – nie udało się sprawdzić ochrony systemu";
    private const string TurnOnHint = "Włączysz ją w „Naprawach i narzędziach”, pozycja „Ochrona systemu”.";

    private static TweakDefinition Caution(string id = "test.caution")
        => TestTweaks.TwoValues(id) with { Risk = RiskLevel.Caution, Warnings = new[] { "Uwaga 1" }, Description = "Opis", Summary = "Podsumowanie" };

    private static TweakDefinition Safe(string id) => TestTweaks.TwoValues(id);

    [Fact]
    public void SeriesRequiresConfirmation_SingleSuggestedSafe_True()
    {
        Assert.True(GuiRules.SeriesRequiresConfirmation(new[] { Safe("a") with { Suggested = true } }, GuiOperation.Apply));
        Assert.False(GuiRules.SeriesRequiresConfirmation(new[] { Safe("a") with { Suggested = false } }, GuiOperation.Apply));
    }

    [Fact]
    public void ConfirmationForItem_SuggestedSafe_ReturnsWindow_NonSuggestedNull()
    {
        var session = Session(new EngineFixture(), Safe("a") with { Suggested = true }, Safe("b"));

        Assert.NotNull(session.ConfirmationForItem("a", GuiOperation.Apply, "jan"));
        Assert.Null(session.ConfirmationForItem("b", GuiOperation.Apply, "jan"));
    }

    [Fact]
    public void SeriesRequiresConfirmation_Table()
    {
        Assert.False(GuiRules.SeriesRequiresConfirmation(new[] { Safe("a") }, GuiOperation.Apply));
        Assert.True(GuiRules.SeriesRequiresConfirmation(new[] { Caution() }, GuiOperation.Apply));
        Assert.True(GuiRules.SeriesRequiresConfirmation(new[] { TestTweaks.Action() }, GuiOperation.Apply));
        Assert.True(GuiRules.SeriesRequiresConfirmation(new[] { Safe("a"), Safe("b") }, GuiOperation.Apply));
    }

    [Fact]
    public void ConfirmationForSeries_TwoSafe_ReturnsWindow()
    {
        var session = Session(new EngineFixture(), Safe("a"), Safe("b"));

        var window = session.ConfirmationForSeries(new[] { "a", "b" }, GuiOperation.Apply, "jan")!;

        Assert.NotNull(window);
        Assert.Equal("Zastosuj zaznaczone", window.Title);
        Assert.Equal("2 pozycje", window.Subtitle);
        Assert.Equal("Zastosuj (2)", window.PrimaryText);
        Assert.Equal(new[] { "a", "b" }, window.Items.Select(item => item.Id));
        Assert.Equal(GuiOperation.Apply, window.Operation);
    }

    [Fact]
    public void ConfirmationForSeries_ItemsFromTwoCategories_ListsBothByTitle()
    {
        var privacy = Safe("p.one") with { Category = "privacy", Title = "Pozycja prywatności" };
        var ux = Safe("u.one") with { Category = "ux", Title = "Pozycja Explorera" };
        var session = Session(new EngineFixture(), privacy, ux);

        var window = session.ConfirmationForSeries(new[] { "p.one", "u.one" }, GuiOperation.Apply, null)!;

        Assert.Equal(new[] { "Pozycja prywatności", "Pozycja Explorera" }, window.Items.Select(item => item.Title));
        Assert.Equal("Zastosuj (2)", window.PrimaryText);
    }

    [Fact]
    public void ConfirmationForSeries_OneSafe_ReturnsNull()
    {
        var session = Session(new EngineFixture(), Safe("a"));
        Assert.Null(session.ConfirmationForSeries(new[] { "a" }, GuiOperation.Apply, null));
    }

    [Fact]
    public void ConfirmationForSeries_OneCaution_ReturnsWindow()
    {
        var session = Session(new EngineFixture(), Caution());

        var window = session.ConfirmationForSeries(new[] { "test.caution" }, GuiOperation.Undo, null)!;

        Assert.Equal("Cofnij zaznaczone", window.Title);
        Assert.Equal("1 pozycja", window.Subtitle);
        Assert.Equal("Cofnij (1)", window.PrimaryText);
        var item = Assert.Single(window.Items);
        Assert.Equal(RiskLevel.Caution, item.Risk);
        Assert.Empty(item.Summary);
        Assert.Empty(item.Warnings);
    }

    [Fact]
    public void ConfirmationForSeries_InvalidInput_Throws()
    {
        var session = Session(new EngineFixture(), Safe("a"), TestTweaks.Action());
        Assert.Throws<ArgumentException>(() => session.ConfirmationForSeries(new[] { "a" }, GuiOperation.Execute, null));
        Assert.Throws<ArgumentException>(() => session.ConfirmationForSeries(new[] { "nie.ma" }, GuiOperation.Apply, null));
        Assert.Throws<ArgumentException>(() => session.ConfirmationForSeries(new[] { "test.action" }, GuiOperation.Apply, null));
    }

    [Theory]
    [InlineData(true, true, 0, PointExpected, null, "Niepotrzebny")]
    [InlineData(true, false, 0, PointWontBeCreated, TurnOnHint, "Niepotrzebny")]
    [InlineData(true, null, 0, PointUnknown, null, "Niepotrzebny")]
    [InlineData(false, false, 1, "Nie – wyłączony w Ustawieniach", null, "Wymagany dla 1 pozycji")]
    [InlineData(true, true, 3, PointExpected, null, "Wymagany dla 3 pozycji")]
    public void Confirmation_Facts_Apply(bool restorePoint, bool? protection, int reboots, string restoreText, string? hint, string rebootText)
    {
        var tweaks = Enumerable.Range(0, 3).Select(i => Safe("t" + i) with { RequiresReboot = i < reboots }).ToArray();
        var session = Session(new EngineFixture(), new FakeSystemProtection { Enabled = protection }, tweaks);
        session.CreateRestorePoint = restorePoint;

        var window = session.ConfirmationForSeries(new[] { "t0", "t1", "t2" }, GuiOperation.Apply, null)!;

        Assert.Equal(restorePoint, window.CreatesRestorePoint);
        Assert.Equal(
            new[]
            {
                new SeriesFact("Punkt przywracania", restoreText) { Hint = hint },
                new SeriesFact("Restart", rebootText),
                new SeriesFact("Cofanie", "Możliwe dla wszystkich, z historii zmian"),
                new SeriesFact("Zakres", "tylko cały komputer"),
            },
            window.Facts);
    }

    /// <summary>Odczyt ochrony to tylko zapowiedź: wyjątek, brak czytnika i zawieszony odczyt nie blokują okna i nie udają wiedzy.</summary>
    [Fact]
    public void Confirmation_ProtectionReadFails_WindowSaysUnknown()
    {
        var throwing = Session(new EngineFixture(), new FakeSystemProtection { Throw = new InvalidOperationException("WMI") }, Safe("a"), Safe("b"));
        var missing = Session(new EngineFixture(), protection: null, Safe("a"), Safe("b"));

        foreach (var session in new[] { throwing, missing })
        {
            var window = session.ConfirmationForSeries(new[] { "a", "b" }, GuiOperation.Apply, null)!;
            Assert.Equal(new SeriesFact("Punkt przywracania", PointUnknown), window.Facts[0]);
            Assert.True(window.CreatesRestorePoint);
        }
    }

    [Fact]
    public void Confirmation_ProtectionReadHangs_WindowOpensWithUnknown()
    {
        using var release = new ManualResetEventSlim();
        var session = new GuiSession(
            new LoadedCatalog(new[] { Safe("a"), Safe("b") }, "sha256:test"), new EngineFixture().CreateServices(), new HangingProtection(release))
        {
            ProtectionReadLimit = TimeSpan.FromMilliseconds(50),
        };

        var window = session.ConfirmationForSeries(new[] { "a", "b" }, GuiOperation.Apply, null)!;
        release.Set();

        Assert.Equal(new SeriesFact("Punkt przywracania", PointUnknown), window.Facts[0]);
    }

    private sealed class HangingProtection(ManualResetEventSlim release) : ISystemProtectionReader
    {
        public bool? IsEnabled()
        {
            release.Wait(TimeSpan.FromSeconds(30));
            return true;
        }
    }

    /// <summary>Punkt powstaje przed pierwszą zmianą, więc włączenie ochrony w tej samej serii już mu nie pomoże.</summary>
    [Fact]
    public void Confirmation_SeriesWithSystemProtectionItem_StillSaysPointWontBeCreated()
    {
        var protection = new FakeSystemProtection { Enabled = false };
        var session = Session(new EngineFixture(), protection, Caution(GuiNav.SystemProtectionId));

        var series = session.ConfirmationForSeries(new[] { GuiNav.SystemProtectionId }, GuiOperation.Apply, null)!;
        var single = session.ConfirmationForItem(GuiNav.SystemProtectionId, GuiOperation.Apply, null)!;

        Assert.Equal(new SeriesFact("Punkt przywracania", PointWontBeCreated) { Hint = TurnOnHint }, series.Facts[0]);
        Assert.Equal(series.Facts[0], single.Facts[0]);
        Assert.Equal(2, protection.Calls);
    }

    [Fact]
    public void Confirmation_PointOffUndoOrNoWindow_ProtectionNotRead()
    {
        var protection = new FakeSystemProtection { Enabled = false };
        var session = Session(new EngineFixture(), protection, Caution(), Safe("a"), TestTweaks.Action());

        session.ConfirmationForSeries(new[] { "test.caution", "a" }, GuiOperation.Undo, null);
        session.ConfirmationForItem("test.caution", GuiOperation.Undo, null);
        session.ConfirmationForItem("test.action", GuiOperation.Execute, null);
        Assert.Null(session.ConfirmationForItem("a", GuiOperation.Apply, null));
        session.CreateRestorePoint = false;
        session.ConfirmationForSeries(new[] { "test.caution", "a" }, GuiOperation.Apply, null);
        session.ConfirmationForItem("test.caution", GuiOperation.Apply, null);

        Assert.Equal(0, protection.Calls);
    }

    [Fact]
    public void Confirmation_Facts_Apply_IrreversibleListed()
    {
        var session = Session(
            new EngineFixture(),
            Safe("a") with { Title = "Pierwsza", Reversible = false },
            Safe("b"),
            Safe("c") with { Title = "Trzecia", Reversible = false });

        var window = session.ConfirmationForSeries(new[] { "a", "b", "c" }, GuiOperation.Apply, null)!;

        Assert.Contains(new SeriesFact("Cofanie", "Niemożliwe dla: Pierwsza; Trzecia"), window.Facts);
    }

    [Fact]
    public void Confirmation_Facts_Undo()
    {
        var session = Session(new EngineFixture(), Safe("a") with { RequiresReboot = true }, Safe("b"));

        var window = session.ConfirmationForSeries(new[] { "a", "b" }, GuiOperation.Undo, null)!;

        Assert.Equal(
            new[]
            {
                new SeriesFact("Punkt przywracania", "Nie – cofanie go nie tworzy"),
                new SeriesFact("Restart", "Wymagany dla 1 pozycji"),
                new SeriesFact("Zakres", "tylko cały komputer"),
            },
            window.Facts);
        Assert.False(window.CreatesRestorePoint);
    }

    [Fact]
    public void ConfirmationForItem_Action_FactsAndPrimary()
    {
        var session = Session(new EngineFixture(), TestTweaks.Action());

        var window = session.ConfirmationForItem("test.action", GuiOperation.Execute, null)!;

        Assert.Equal("Uruchom", window.Title);
        Assert.Equal("Akcja", window.Subtitle);
        Assert.Equal("Uruchom", window.PrimaryText);
        Assert.Equal(new[] { new SeriesFact("Cofanie", "Niemożliwe – akcji nie da się cofnąć") }, window.Facts);
        Assert.False(window.CreatesRestorePoint);
        var technical = Assert.Single(Assert.Single(window.Items).Technical);
        Assert.Equal(new SeriesFact("Polecenie", "Skrypt PowerShell"), technical);
        Assert.False(window.HasSections);
    }

    [Fact]
    public void ConfirmationForItem_SafeTweak_IsNull()
    {
        var session = Session(new EngineFixture(), Safe("a"));
        Assert.Null(session.ConfirmationForItem("a", GuiOperation.Apply, null));
    }

    [Fact]
    public void ConfirmationForItem_Caution_UsesOperationNameAndTitle()
    {
        var session = Session(new EngineFixture(), Caution());

        var window = session.ConfirmationForItem("test.caution", GuiOperation.Apply, null)!;

        Assert.Equal("Zastosuj", window.Title);
        Assert.Equal("Dwie wartości", window.Subtitle);
        Assert.Equal("Zastosuj", window.PrimaryText);
    }

    [Fact]
    public void ConfirmationForItem_InvalidInput_Throws()
    {
        var session = Session(new EngineFixture(), Caution(), TestTweaks.Action());
        Assert.Throws<ArgumentException>(() => session.ConfirmationForItem("nie.ma", GuiOperation.Apply, null));
        Assert.Throws<ArgumentException>(() => session.ConfirmationForItem("test.caution", GuiOperation.Execute, null));
        Assert.Throws<ArgumentException>(() => session.ConfirmationForItem("test.action", GuiOperation.Apply, null));
    }

    /// <summary>Zakres mówi fakt okna, więc pozycja go nie powtarza; bez nazwy konta zostaje „bieżące konto”.</summary>
    [Theory]
    [InlineData(2, 1, "jan", "2 dla konta jan, 1 dla całego komputera")]
    [InlineData(2, 0, "jan", "konto jan")]
    [InlineData(0, 2, "jan", "tylko cały komputer")]
    [InlineData(1, 2, null, "1 dla bieżącego konta, 2 dla całego komputera")]
    [InlineData(2, 0, "  ", "bieżące konto")]
    public void Confirmation_Facts_Scope(int user, int machine, string? userName, string expected)
    {
        var tweaks = Enumerable.Range(0, user + machine).Select(i => Safe("t" + i) with { Scope = i < user ? TweakScope.User : TweakScope.Machine }).ToArray();
        var session = Session(new EngineFixture(), tweaks);

        foreach (var operation in new[] { GuiOperation.Apply, GuiOperation.Undo })
        {
            var window = session.ConfirmationForSeries(tweaks.Select(tweak => tweak.Id).ToList(), operation, userName)!;

            Assert.Equal(expected, Fact(window, "Zakres"));
            Assert.All(window.Items, item => Assert.Empty(item.Notes));

            // Przy zakresie mieszanym rozwinięcie mówi, czyja jest pozycja; przy jednym zakresie wystarcza fakt.
            var account = string.IsNullOrWhiteSpace(userName) ? "Dotyczy bieżącego konta." : "Dotyczy konta jan.";
            var mixed = user > 0 && machine > 0;
            Assert.All(window.Items.Take(user), item => Assert.Equal(mixed ? new[] { account } : Array.Empty<string>(), item.OwnFacts));
            Assert.All(window.Items.Skip(user), item => Assert.Equal(mixed ? new[] { "Dotyczy wszystkich kont na tym komputerze." } : Array.Empty<string>(), item.OwnFacts));
        }
    }

    /// <summary>Restart komputera obejmuje Eksploratora i logowanie, więc przy nim dopisku nie ma.</summary>
    [Theory]
    [InlineData(0, 0, 0, "Niepotrzebny")]
    [InlineData(0, 1, 0, "Niepotrzebny; 1 zmianę widać po restarcie Eksploratora")]
    [InlineData(0, 0, 2, "Niepotrzebny; 2 zmiany widać po ponownym zalogowaniu")]
    [InlineData(0, 5, 1, "Niepotrzebny; 5 zmian widać po restarcie Eksploratora; 1 zmianę widać po ponownym zalogowaniu")]
    [InlineData(1, 1, 1, "Wymagany dla 1 pozycji")]
    public void Confirmation_Facts_RestartSaysWhenChangesShow(int reboots, int explorer, int signIn, string expected)
    {
        var tweaks = Enumerable.Range(0, 7).Select(i => Safe("t" + i) with
        {
            RequiresReboot = i < reboots,
            EffectAfter = i < reboots ? null : i < reboots + explorer ? EffectAfter.ExplorerRestart : i < reboots + explorer + signIn ? EffectAfter.SignIn : null,
        }).ToArray();
        var session = Session(new EngineFixture(), tweaks);

        foreach (var operation in new[] { GuiOperation.Apply, GuiOperation.Undo })
        {
            var window = session.ConfirmationForSeries(tweaks.Select(tweak => tweak.Id).ToList(), operation, "jan")!;

            Assert.Equal(expected, Fact(window, "Restart"));
            Assert.All(window.Items, item => Assert.Empty(item.Notes));
            Assert.Equal(
                Enumerable.Repeat("Zadziała po ponownym uruchomieniu.", reboots)
                    .Concat(Enumerable.Repeat("Efekt będzie widać po ponownym uruchomieniu Eksploratora.", explorer))
                    .Concat(Enumerable.Repeat("Zmiana zadziała po ponownym zalogowaniu.", signIn)),
                window.Items.SelectMany(item => item.OwnFacts));
        }
    }

    /// <summary>Napis o organizacji pada raz, w faktach serii; cofnięcie go zdejmuje, więc przy cofaniu go nie ma.</summary>
    [Fact]
    public void Confirmation_Facts_Organization()
    {
        var tweaks = new[]
        {
            Safe("s1") with { OrganizationNotice = OrganizationNotice.Settings },
            Caution("s2") with { OrganizationNotice = OrganizationNotice.Settings, Warnings = Array.Empty<string>(), Notes = new[] { "Uwaga pozycji." } },
            Safe("e1") with { OrganizationNotice = OrganizationNotice.Edge },
        };
        var session = Session(new EngineFixture(), tweaks);
        var ids = tweaks.Select(tweak => tweak.Id).ToList();

        var apply = session.ConfirmationForSeries(ids, GuiOperation.Apply, "jan")!;
        var undo = session.ConfirmationForSeries(ids, GuiOperation.Undo, "jan")!;

        Assert.Equal("pojawi się napis o zarządzaniu przez organizację (2 zmiany)", Fact(apply, "Ustawienia Windows"));
        Assert.Equal("traktuje zmienione ustawienia jako narzucone przez organizację i nie pozwala ich zmienić (1 zmiana)", Fact(apply, "Microsoft Edge"));
        Assert.Equal(new[] { "Punkt przywracania", "Restart", "Cofanie", "Zakres", "Ustawienia Windows", "Microsoft Edge" }, apply.Facts.Select(fact => fact.Name));
        Assert.Equal(new[] { "Uwaga pozycji." }, apply.Items.SelectMany(item => item.Notes));
        const string Settings = "W Ustawieniach pojawi się napis, że niektórymi ustawieniami zarządza organizacja.";
        Assert.Equal(
            new[] { Settings, Settings, "Edge traktuje te ustawienia jako narzucone przez organizację i nie pozwala ich zmienić." },
            apply.Items.Select(item => Assert.Single(item.OwnFacts)));
        Assert.All(undo.Items, item => Assert.Empty(item.OwnFacts));
        Assert.Equal(new[] { "Punkt przywracania", "Restart", "Zakres" }, undo.Facts.Select(fact => fact.Name));
    }

    /// <summary>Jedna pozycja: bez sekcji, a to, czego fakty nie mówią o tej pozycji, stoi pod nią pełnym zdaniem.</summary>
    [Theory]
    [InlineData(true, null, "Zadziała po ponownym uruchomieniu.", "Wymagany dla 1 pozycji")]
    [InlineData(false, EffectAfter.ExplorerRestart, "Efekt będzie widać po ponownym uruchomieniu Eksploratora.", "Niepotrzebny")]
    [InlineData(false, EffectAfter.SignIn, "Zmiana zadziała po ponownym zalogowaniu.", "Niepotrzebny")]
    public void ConfirmationForItem_NotesSayWhenItWorks(bool reboot, EffectAfter? effect, string expected, string restart)
    {
        var tweak = Caution("one") with
        {
            Scope = TweakScope.User, RequiresReboot = reboot, EffectAfter = effect, Notes = new[] { "Uwaga pozycji." }, OrganizationNotice = OrganizationNotice.Settings,
        };
        var session = Session(new EngineFixture(), tweak);

        var apply = session.ConfirmationForItem("one", GuiOperation.Apply, "jan")!;
        var undo = session.ConfirmationForItem("one", GuiOperation.Undo, "jan")!;

        Assert.False(apply.HasSections);
        Assert.False(undo.HasSections);
        Assert.Equal(
            new[] { "Uwaga pozycji.", "W Ustawieniach pojawi się napis, że niektórymi ustawieniami zarządza organizacja.", expected },
            Assert.Single(apply.Items).Notes);
        Assert.Equal(new[] { expected }, Assert.Single(undo.Items).Notes);
        Assert.Empty(apply.Items[0].OwnFacts);
        Assert.False(apply.Items[0].DescriptionFirst);
        Assert.Equal(restart, Fact(apply, "Restart"));
        Assert.Equal("konto jan", Fact(apply, "Zakres"));
        Assert.DoesNotContain(apply.Facts, fact => fact.Name == "Ustawienia Windows");
    }

    /// <summary>„Przeczytaj…” dostaje przy zastosowaniu każdą pozycję ryzykowną, z ostrzeżeniem albo bez cofania.</summary>
    [Theory]
    [InlineData(RiskLevel.Safe, false, true, false)]
    [InlineData(RiskLevel.Safe, true, true, true)]
    [InlineData(RiskLevel.Safe, false, false, true)]
    [InlineData(RiskLevel.Caution, false, true, true)]
    [InlineData(RiskLevel.Experimental, false, true, true)]
    [InlineData(RiskLevel.Experimental, true, false, true)]
    public void Confirmation_ReadFirst(RiskLevel risk, bool warning, bool reversible, bool expected)
    {
        var tweak = Safe("a") with { Risk = risk, Reversible = reversible, Warnings = warning ? new[] { "Szkoda." } : Array.Empty<string>(), Notes = new[] { "Uwaga." } };
        var session = Session(new EngineFixture(), tweak, Safe("b"));

        var window = session.ConfirmationForSeries(new[] { "a", "b" }, GuiOperation.Apply, null)!;

        Assert.True(window.HasSections);
        Assert.Equal(new[] { expected, false }, window.Items.Select(item => item.ReadFirst));
        Assert.Equal(tweak.Warnings, window.Items[0].Warnings);
        Assert.Equal(tweak.Notes, window.Items[0].Notes);
    }

    /// <summary>
    /// Cofanie: ryzyko, ostrzeżenia, uwagi, opis i napis o organizacji mówią o zastosowaniu, więc zostaje tylko ostrzeżenie oznaczone w
    /// <c>undoWarnings</c>, w kolejności z katalogu. Seria i pojedyncze „Cofnij” pokazują to samo.
    /// </summary>
    [Theory]
    [InlineData(RiskLevel.Safe)]
    [InlineData(RiskLevel.Experimental)]
    public void Confirmation_Undo_ShowsOnlyUndoWarnings(RiskLevel risk)
    {
        var marked = Safe("marked") with
        {
            Risk = risk,
            Summary = "Opis zastosowania.",
            Warnings = new[] { "Szkoda pierwsza.", "Szkoda zastosowania.", "Szkoda trzecia." },
            UndoWarnings = new[] { 3, 1 },
            Notes = new[] { "Uwaga." },
            OrganizationNotice = OrganizationNotice.Edge,
            RequiresReboot = true,
        };
        var plain = marked with { Id = "plain", UndoWarnings = Array.Empty<int>() };
        var session = Session(new EngineFixture(), marked, plain);

        var window = session.ConfirmationForSeries(new[] { "marked", "plain" }, GuiOperation.Undo, "jan")!;
        var single = Assert.Single(session.ConfirmationForItem("marked", GuiOperation.Undo, "jan")!.Items);

        Assert.True(window.HasSections);
        Assert.Equal(new[] { true, false }, window.Items.Select(item => item.ReadFirst));
        Assert.Equal(new[] { "Szkoda pierwsza.", "Szkoda trzecia." }, window.Items[0].Warnings);
        Assert.Empty(window.Items[1].Warnings);
        Assert.All(window.Items, item =>
        {
            Assert.Empty(item.Summary);
            Assert.Empty(item.Notes);
            Assert.Equal(new[] { "Zadziała po ponownym uruchomieniu." }, item.OwnFacts);
            Assert.False(item.DescriptionFirst);
            Assert.NotEmpty(item.Technical);
        });
        Assert.DoesNotContain(window.Facts, fact => fact.Name is "Microsoft Edge" or "Ustawienia Windows");

        Assert.Equal(window.Items[0].Warnings, single.Warnings);
        Assert.Empty(single.Summary);
        Assert.Equal(new[] { "Zadziała po ponownym uruchomieniu." }, single.Notes);
    }

    /// <summary>Pozycje z okna, w którym błąd zauważono: przy cofaniu nie zostaje po nich żadne ostrzeżenie ani uwaga, PL i EN.</summary>
    [Theory]
    [InlineData(UiLanguage.Polish)]
    [InlineData(UiLanguage.English)]
    public void Confirmation_Undo_BuiltInDiagnosticItems_AreAmongOthers(UiLanguage language)
    {
        using var _ = L.Use(language);
        var tweaks = Translated("privacy.diagtrack", "privacy.diagnostic-data-required");
        var session = Session(new EngineFixture(), tweaks);
        var ids = tweaks.Select(tweak => tweak.Id).ToList();

        var undo = session.ConfirmationForSeries(ids, GuiOperation.Undo, "dso")!;
        var apply = session.ConfirmationForSeries(ids, GuiOperation.Apply, "dso")!;

        Assert.All(undo.Items, item => Assert.False(item.ReadFirst));
        var shown = undo.Facts.Select(fact => fact.Value)
            .Concat(undo.Items.SelectMany(item => item.Warnings.Concat(item.Notes).Concat(item.OwnFacts).Append(item.Summary).Concat(item.Technical.Select(fact => fact.Value))))
            .ToList();
        var applyOnly = tweaks.SelectMany(tweak => tweak.Warnings.Concat(ItemFacts.Notes(tweak)).Append(tweak.Summary)).ToList();
        Assert.True(applyOnly.Count >= 5);
        Assert.Empty(shown.Intersect(applyOnly));

        Assert.All(apply.Items, item => Assert.True(item.ReadFirst));
        Assert.Equal(tweaks.SelectMany(tweak => tweak.Warnings), apply.Items.SelectMany(item => item.Warnings));
        Assert.Equal(tweaks.SelectMany(tweak => tweak.Notes), apply.Items.SelectMany(item => item.Notes));
    }

    /// <summary>Szkoda przy cofaniu stoi w „Przeczytaj…”, a pojedyncze „Cofnij” mówi to samo, także przy bezpiecznej „Ochronie systemu”.</summary>
    [Theory]
    [InlineData("privacy.spotlight", 1)]
    [InlineData("privacy.inking-typing-improve", 1)]
    [InlineData(GuiNav.SystemProtectionId, 1)]
    [InlineData("sec.take-ownership-menu", 2)]
    public void Confirmation_Undo_BuiltInMarkedItems_WarnOnEveryPath(string id, int number)
    {
        var tweak = Translated(id).Single();
        var session = Session(new EngineFixture(), tweak, Safe("b"));

        var series = session.ConfirmationForSeries(new[] { id, "b" }, GuiOperation.Undo, "dso")!;
        var one = session.ConfirmationForSeries(new[] { id }, GuiOperation.Undo, "dso");
        var single = session.ConfirmationForItem(id, GuiOperation.Undo, "dso");

        Assert.Equal(new[] { true, false }, series.Items.Select(item => item.ReadFirst));
        foreach (var window in new[] { series, one, single })
        {
            Assert.NotNull(window);
            Assert.Equal(new[] { tweak.Warnings[number - 1] }, window!.Items[0].Warnings);
        }

        // Bez zgody silnik nie rusza, tak jak przy każdej pozycji z potwierdzeniem.
        Assert.Contains("wymaga potwierdzenia", Assert.Single(session.Run(id, GuiOperation.Undo, confirmed: false).Lines).Text, StringComparison.Ordinal);
    }

    /// <summary>Pozycja do przeczytania bez własnych ostrzeżeń i uwag mówi od razu, co robi; cofanie nie, bo opis mówi o zastosowaniu.</summary>
    [Theory]
    [InlineData(RiskLevel.Caution, false, false, true)]
    [InlineData(RiskLevel.Caution, true, false, false)]
    [InlineData(RiskLevel.Caution, false, true, false)]
    [InlineData(RiskLevel.Safe, false, false, false)]
    public void Confirmation_DescriptionFirst(RiskLevel risk, bool warning, bool note, bool expected)
    {
        // Zdania o restarcie i organizacji nie są własnymi uwagami, więc niczego nie wyłączają.
        var tweak = Safe("a") with
        {
            Risk = risk,
            RequiresReboot = true,
            OrganizationNotice = OrganizationNotice.Edge,
            Warnings = warning ? new[] { "Szkoda." } : Array.Empty<string>(),
            Notes = note ? new[] { "Uwaga." } : Array.Empty<string>(),
        };
        var session = Session(new EngineFixture(), tweak, Safe("b"));

        Assert.Equal(expected, session.ConfirmationForSeries(new[] { "a", "b" }, GuiOperation.Apply, null)!.Items[0].DescriptionFirst);
        Assert.False(session.ConfirmationForSeries(new[] { "a", "b" }, GuiOperation.Undo, null)!.Items[0].DescriptionFirst);
    }

    /// <summary>Czas trwania, internet i „punkt nie powstanie” to uwagi naprawy: okno zgody musi je mieć obok ostrzeżeń.</summary>
    [Fact]
    public void ConfirmationForItem_Action_KeepsNotes()
    {
        var action = TestTweaks.Action() with
        {
            Risk = RiskLevel.Caution, RequiresReboot = true, Warnings = new[] { "Szkoda." }, Notes = new[] { "Trwa do 30 minut.", "Wymaga internetu." },
        };

        var item = Assert.Single(Session(new EngineFixture(), action).ConfirmationForItem("test.action", GuiOperation.Execute, null)!.Items);

        Assert.Equal(new[] { "Trwa do 30 minut.", "Wymaga internetu.", "Zadziała po ponownym uruchomieniu." }, item.Notes);
        Assert.Equal(new[] { "Szkoda." }, item.Warnings);
    }

    /// <summary>Trzynaście sugerowanych, tak jak widzi je świeży komputer z wyłączoną ochroną systemu.</summary>
    [Fact]
    public void Confirmation_ThirteenSuggested_Facts()
    {
        var suggested = BuiltIn.Where(tweak => tweak.Suggested && tweak.Id != "privacy.tailored-experiences").ToArray();
        var session = Session(new EngineFixture(), new FakeSystemProtection { Enabled = false }, suggested);

        var window = session.ConfirmationForSeries(suggested.Select(tweak => tweak.Id).ToList(), GuiOperation.Apply, "dso")!;

        Assert.Equal("Zastosuj (13)", window.PrimaryText);
        Assert.Equal(new SeriesFact("Punkt przywracania", PointWontBeCreated) { Hint = TurnOnHint }, window.Facts[0]);
        Assert.Equal("Niepotrzebny; 1 zmianę widać po restarcie Eksploratora", Fact(window, "Restart"));
        Assert.Equal("Możliwe dla wszystkich, z historii zmian", Fact(window, "Cofanie"));
        Assert.Equal("9 dla konta dso, 4 dla całego komputera", Fact(window, "Zakres"));
        Assert.Equal("pojawi się napis o zarządzaniu przez organizację (2 zmiany)", Fact(window, "Ustawienia Windows"));
        Assert.Equal(
            new[] { "privacy.diagnostic-data-required", "privacy.diagtrack" },
            window.Items.Where(item => item.ReadFirst).Select(item => item.Id).OrderBy(id => id, StringComparer.Ordinal));
        Assert.Equal(suggested.Select(tweak => tweak.Summary), window.Items.Select(item => item.Summary));
    }

    /// <summary>
    /// Zdania, które okno i panel dopisują z danych (konto, organizacja, restart, Eksplorator, logowanie), nie mają odpowiednika w uwagach katalogu.
    /// Zakaz musi rozpoznać każde takie zdanie programu, więc zmiana jego brzmienia nie wyłączy reguły po cichu.
    /// </summary>
    [Theory]
    [InlineData(UiLanguage.Polish, "dso")]
    [InlineData(UiLanguage.Polish, null)]
    [InlineData(UiLanguage.English, "dso")]
    [InlineData(UiLanguage.English, null)]
    public void Confirmation_WholeCatalog_NotesDoNotRepeatProgramSentences(UiLanguage language, string? userName)
    {
        using var _ = L.Use(language);
        var tweaks = CatalogTranslation.Translate(CatalogLoader.Load(BuiltInCatalog.Sources)).Definitions.Where(tweak => tweak.Kind == TweakKind.Tweak).ToArray();
        var window = Session(new EngineFixture(), tweaks).ConfirmationForSeries(tweaks.Select(tweak => tweak.Id).ToList(), GuiOperation.Apply, userName)!;

        foreach (var (tweak, item) in tweaks.Zip(window.Items, (tweak, item) => (tweak, item)))
        {
            var program = item.OwnFacts.Concat(ItemFacts.Notes(tweak).Except(tweak.Notes)).ToList();
            Assert.NotEmpty(program);
            Assert.All(program, sentence => Assert.True(CatalogTextLimitsTests.RepeatsProgram(tweak, sentence, language).Count > 0, $"{tweak.Id}: zakaz nie rozpoznaje „{sentence}”"));
            Assert.All(item.Notes, note => Assert.True(CatalogTextLimitsTests.RepeatsProgram(tweak, note, language).Count == 0, $"{tweak.Id}: uwaga powtarza program: „{note}”"));
        }
    }

    /// <summary>
    /// Cały katalog w jednej serii: przy zastosowaniu żadne ostrzeżenie nie ginie, a do „Pozostałych” trafia tylko to, co bezpieczne, odwracalne
    /// i bez ostrzeżeń. Przy cofaniu „Przeczytaj…” ma dokładnie pozycje z <c>undoWarnings</c>, a reszta sam tytuł.
    /// </summary>
    [Theory]
    [InlineData(GuiOperation.Apply)]
    [InlineData(GuiOperation.Undo)]
    public void Confirmation_WholeCatalog_NothingRiskyAmongOthers(GuiOperation operation)
    {
        var tweaks = BuiltIn.Where(tweak => tweak.Kind == TweakKind.Tweak).ToArray();
        var session = Session(new EngineFixture(), tweaks);
        var apply = operation == GuiOperation.Apply;

        var window = session.ConfirmationForSeries(tweaks.Select(tweak => tweak.Id).ToList(), operation, "dso")!;

        Assert.Equal(tweaks.Select(tweak => tweak.Id), window.Items.Select(item => item.Id));
        foreach (var (tweak, item) in tweaks.Zip(window.Items, (tweak, item) => (tweak, item)))
        {
            Assert.Equal(apply ? tweak.Warnings : tweak.Warnings.Where((_, index) => tweak.UndoWarnings.Contains(index + 1)), item.Warnings);
            Assert.Equal(apply ? tweak.Notes : Array.Empty<string>(), item.Notes);
            Assert.Equal(apply ? tweak.Summary : string.Empty, item.Summary);
            Assert.NotEmpty(item.Technical);
            Assert.Equal(apply ? tweak.Risk != RiskLevel.Safe || tweak.Warnings.Count > 0 || !tweak.Reversible : tweak.UndoWarnings.Count > 0, item.ReadFirst);
        }

        Assert.Contains(window.Items, item => item.ReadFirst);
        Assert.Contains(window.Items, item => !item.ReadFirst);
    }

    [Fact]
    public void Confirmation_Technical_FromPreview()
    {
        var f = new EngineFixture();
        f.Registry.Set(TestTweaks.Path, "Delay", RegValue.FromString("400"));
        var tweak = TestTweaks.TwoValues("t.delay") with
        {
            Registry = new[]
            {
                new RegistryEntry { Path = TestTweaks.Path, Name = "Delay", Value = RegValue.FromString("10"), Original = RegValue.FromString("400") },
            },
        };
        var preview = f.CreateEngine().Preview(tweak).Single();
        var session = Session(f, tweak, Safe("b"));

        var apply = session.ConfirmationForSeries(new[] { "t.delay", "b" }, GuiOperation.Apply, null)!.Items[0].Technical;
        var undo = session.ConfirmationForSeries(new[] { "t.delay", "b" }, GuiOperation.Undo, null)!.Items[0].Technical;

        Assert.Equal(
            new[]
            {
                new SeriesFact("Gdzie", preview.Description),
                new SeriesFact("Zmiana", preview.Current + " na " + preview.Target),
            },
            apply);
        Assert.Contains("400", apply[1].Value, StringComparison.Ordinal);
        Assert.Contains("10", apply[1].Value, StringComparison.Ordinal);
        Assert.Equal(
            new[]
            {
                new SeriesFact("Gdzie", preview.Description),
                new SeriesFact("Zmiana", "przywrócenie stanu sprzed zmiany z historii"),
            },
            undo);
    }

    [Fact]
    public void Confirmation_PreviewThrows_ShowsUnavailable()
    {
        var f = new EngineFixture();
        var services = new EngineServices
        {
            Registry = new ThrowingRegistry(),
            Services = f.Services,
            Scripts = f.Scripts,
            Launcher = f.Launcher,
            Journal = f.Journal,
            RestorePoints = f.RestorePoints,
            SystemInfo = f.SystemInfo,
            User = f.User,
            Log = f.Log,
            Clock = f.Clock,
        };
        var session = new GuiSession(new LoadedCatalog(new[] { Safe("a"), Safe("b") }, "sha256:test"), services);

        var window = session.ConfirmationForSeries(new[] { "a", "b" }, GuiOperation.Apply, null)!;

        var technical = Assert.Single(window.Items[0].Technical);
        Assert.Equal(new SeriesFact("Szczegóły", "niedostępne: rejestr padł"), technical);
        Assert.Contains(f.Log.Lines, line => line.StartsWith("WARN [Gui]", StringComparison.Ordinal) && line.EndsWith("rejestr padł", StringComparison.Ordinal));
    }

    private sealed class ThrowingRegistry : IRegistry
    {
        public RegistryReadResult Read(string path, string name) => throw new InvalidOperationException("rejestr padł");

        public void Write(string path, string name, RegValue value) => throw new InvalidOperationException("rejestr padł");

        public ReadStatus KeyStatus(string path) => throw new InvalidOperationException("rejestr padł");

        public System.Collections.Generic.IReadOnlyList<string> SubKeyNames(string path) => throw new InvalidOperationException("rejestr padł");

        public System.Collections.Generic.IReadOnlyList<string> ValueNames(string path) => throw new InvalidOperationException("rejestr padł");

        public bool DeleteKeyIfEmpty(string path) => throw new InvalidOperationException("rejestr padł");

        public void DeleteKeyTree(string path) => throw new InvalidOperationException("rejestr padł");
    }
}
