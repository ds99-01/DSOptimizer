using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Unit.Support;
using Xunit;

namespace DSOptimizer.Tests.Unit.Catalog;

/// <summary>Pozycje kategorii ux (partia C1): wartości z docs/zrodla/2026-10-17-partia-c1-zrodla.md i z odczytu VM 26H2.</summary>
public class UxCatalogTests
{
    private static TweakDefinition Get(string id)
        => CatalogLoader.Load(BuiltInCatalog.Sources).Definitions.Single(d => d.Id == id);

    /// <summary>Kolejność na liście = kolejność w pliku: najpierw to, czego ludzie szukają zaraz po instalacji Windows. Kategoria nie ma grup.</summary>
    [Fact]
    public void UxEntries_AreInListOrder()
    {
        var ux = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions.Where(d => d.Category == "ux").ToList();
        Assert.Equal(
            new[]
            {
                "ux.file-extensions", "ux.hidden-files", "ux.explorer-this-pc", "ux.taskbar-left", "ux.taskbar-task-view", "ux.taskbar-search",
                "ux.taskbar-end-task", "ux.classic-context-menu", "ux.menu-delay", "ux.game-dvr-policy",
            },
            ux.Select(d => d.Id));
        Assert.All(ux, d => Assert.Null(d.Group));
    }

    [Theory]
    [InlineData("ux_menu", "ux.menu-delay")]
    [InlineData("ux_gamedvr", "ux.game-dvr-policy")]
    public void LegacyAlias_PointsToExactlyOneEntry(string alias, string id)
    {
        var owners = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions.Where(d => d.Aliases.Contains(alias)).Select(d => d.Id).ToList();
        Assert.Equal(new[] { id }, owners);
    }

    [Fact]
    public void MenuDelay_IsUserStringWithVmDefault400()
    {
        var def = Get("ux.menu-delay");
        Assert.Equal(TweakScope.User, def.Scope);
        Assert.Equal(RiskLevel.Safe, def.Risk);
        var entry = Assert.Single(def.Registry);
        Assert.Equal(@"HKCU\Control Panel\Desktop", entry.Path);
        Assert.Equal("MenuShowDelay", entry.Name);
        Assert.Equal(RegValue.FromString("10"), entry.Value);
        Assert.Equal(RegValue.FromString("400"), entry.Original);
        // Pomiar 2026-12-28 (Pro i Home): restart Eksploratora nic nie zmienia, skutek jest po ponownym zalogowaniu.
        Assert.Equal(EffectAfter.SignIn, def.EffectAfter);
        Assert.Empty(def.Warnings);
        Assert.Contains("po wylogowaniu i ponownym zalogowaniu: Windows czyta tę wartość przy logowaniu, a restart Eksploratora nic nie zmienia", Doc(def.Id), StringComparison.Ordinal);
        // Które programy ignorują ustawienie, nie sprawdzono, więc skutek nie jest obiecany wszędzie.
        Assert.Equal(new[] { "Część programów może to ustawienie ignorować." }, def.Notes);
    }

    private static string Doc(string id) => File.ReadAllText(RepoRoot.Combine("docs", "tweaks", id + ".md"), Encoding.UTF8);

    /// <summary>Wszystkie teksty pozycji poza tytułem, razem z uwagami: zakaz ma widzieć zdanie w każdym polu.</summary>
    private static string AllText(TweakDefinition def)
        => string.Join(" ", new[] { def.Summary, def.Description }.Concat(def.Warnings).Concat(def.Notes));

    [Fact]
    public void GameDvrUser_IsNotPortedButDocumented()
    {
        // Brak źródła MS dla skutku GameDVR_Enabled=0 (spec 11: pozycja odpada), więc nie ma jej w katalogu; docs z werdyktem zostają.
        var ids = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions.Select(d => d.Id);
        Assert.DoesNotContain("ux.game-dvr", ids);
        var docs = File.ReadAllText(RepoRoot.Combine("docs", "tweaks", "ux.game-dvr.md"), Encoding.UTF8);
        Assert.Contains("Nie ma w programie", docs, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GameDvrPolicy_IsMachinePolicyRemovedOnUndo()
    {
        var def = Get("ux.game-dvr-policy");
        Assert.Equal(TweakScope.Machine, def.Scope);
        Assert.Equal(RiskLevel.Caution, def.Risk);
        var entry = Assert.Single(def.Registry);
        Assert.Equal(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR", entry.Path);
        Assert.Equal("AllowGameDVR", entry.Name);
        Assert.Equal(RegValue.FromDWord(0), entry.Value);
        Assert.Equal(RegValue.Absent, entry.Original);
    }

    /// <summary>Egzekwowania polityki nie sprawdzono, a Microsoft opisuje ją tylko dla Windows 10 bez Home: pozycja mówi to wprost.</summary>
    [Fact]
    public void GameDvrPolicy_SaysEffectIsNotConfirmed()
    {
        var def = Get("ux.game-dvr-policy");
        Assert.Contains("skutku nie potwierdzono", def.Summary, StringComparison.Ordinal);
        Assert.Contains("Pasek gier zostaje", def.Summary, StringComparison.Ordinal);
        Assert.Equal(
            new[]
            {
                "W Windows 11 i w edycji Home blokada może nie działać.",
                "W Ustawieniach może pojawić się komunikat, że niektórymi ustawieniami zarządza organizacja.",
            },
            def.Notes);
        Assert.Null(def.OrganizationNotice);
        Assert.Contains("działa tylko w Windows 10, w edycjach Pro i wyższych", def.Description, StringComparison.Ordinal);
        Assert.Contains("„The policy is only enforced in Windows 10 for desktop”", Doc(def.Id), StringComparison.Ordinal);
        Assert.Contains("**Nie testowano**, czy polityka jest egzekwowana na 26H2 Home/Pro", Doc(def.Id), StringComparison.Ordinal);
    }

    [Fact]
    public void AppCaptureEnabled_IsNotInCatalog()
    {
        // Na 26H2 wartość nie istnieje (VM), a źródło MS brak: nie wchodzi do katalogu.
        var names = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions.SelectMany(d => d.Registry).Select(e => e.Name);
        Assert.DoesNotContain("AppCaptureEnabled", names);
    }

    // Kolejność ma znaczenie: pierwszy klucz zapisywały też wersje do 4.0.8, drugi jest potrzebny w nowszym menu Windows 11.
    private static readonly string[] ClassicMenuKeys =
    {
        @"HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32",
        @"HKCU\Software\Classes\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}\InprocServer32",
    };

    [Fact]
    public void ClassicContextMenu_IsEmptyDefaultStringInUserClasses()
    {
        var def = Get("ux.classic-context-menu");
        Assert.Equal(TweakKind.Tweak, def.Kind);
        Assert.Equal(TweakScope.User, def.Scope);
        Assert.Equal(RiskLevel.Caution, def.Risk);
        Assert.False(def.Suggested);
        Assert.False(def.RequiresReboot);
        Assert.Equal(ClassicMenuKeys, def.Registry.Select(e => e.Path));
        Assert.All(def.Registry, entry =>
        {
            Assert.Equal(string.Empty, entry.Name);
            Assert.Equal(RegValue.FromString(string.Empty), entry.Value);
            Assert.Equal(RegValue.Absent, entry.Original);
        });
    }

    [Fact]
    public void TaskbarEndTask_IsUserDwordOneInDeveloperSettings()
    {
        var def = Get("ux.taskbar-end-task");
        Assert.Equal(TweakKind.Tweak, def.Kind);
        Assert.Equal(TweakScope.User, def.Scope);
        Assert.Equal(RiskLevel.Safe, def.Risk);
        Assert.False(def.Suggested);
        Assert.False(def.RequiresReboot);
        var entry = Assert.Single(def.Registry);
        Assert.Equal(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings", entry.Path);
        Assert.Equal("TaskbarEndTask", entry.Name);
        Assert.Equal(RegValue.FromDWord(1), entry.Value);
        Assert.Equal(RegValue.Absent, entry.Original);
    }

    [Fact]
    public void ClassicContextMenu_TextStaysWithinObservation()
    {
        var def = Get("ux.classic-context-menu");
        var text = AllText(def);
        Assert.DoesNotContain("pełne", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Pokaż więcej opcji", text, StringComparison.Ordinal);
        Assert.Contains("klasyczne menu Win32", Doc(def.Id), StringComparison.Ordinal);
        Assert.Equal(new[] { "Microsoft nie opisuje tego ustawienia; test potwierdził je na pulpicie i na plikach." }, def.Notes);
        Assert.Contains("Nie sprawdzono prawego kliknięcia na folderze i na pustym miejscu w folderze ani nowszego menu w Windows Home.", def.Description, StringComparison.Ordinal);
        Assert.Contains("Nie sprawdzono prawego kliknięcia na pustym miejscu w folderze ani na folderze.", Doc(def.Id), StringComparison.Ordinal);
        Assert.Contains("Nie sprawdzono obu kluczy na Home z nowszym menu.", Doc(def.Id), StringComparison.Ordinal);
    }

    [Fact]
    public void TaskbarEndTask_WarnsNeutrallyAboutProcessTermination()
    {
        var def = Get("ux.taskbar-end-task");
        Assert.DoesNotContain("bez zapisywania danych", AllText(def), StringComparison.Ordinal);
        Assert.DoesNotContain("zawiesz", AllText(def), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Niezapisane dane w programie zamkniętym przez „Zakończ zadanie” mogą przepaść.", Assert.Single(def.Warnings));
        Assert.Contains("„Zakończ zadanie” kończy proces programu", Doc(def.Id), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ux.classic-context-menu")]
    [InlineData("ux.taskbar-end-task")]
    public void ConvenienceItems_NeedExplorerRestart_DocPointsToAction(string id)
    {
        // O restarcie Eksploratora mówi pole danych, a dokument podaje akcję i to, że program sam niczego nie restartuje.
        Assert.Equal(EffectAfter.ExplorerRestart, Get(id).EffectAfter);
        var doc = Doc(id);
        Assert.Contains("użyj akcji `tools.restart-explorer` albo zaloguj się ponownie", doc, StringComparison.Ordinal);
        Assert.Contains("DSOptimizer sam Eksploratora nie restartuje", doc, StringComparison.Ordinal);
    }

    /// <summary>Kategoria ma jeden opis w summary; reguły długości są w <see cref="CatalogTextLimitsTests"/>.</summary>
    [Fact]
    public void UxEntries_HaveOneDescriptionAndAreValid()
    {
        var ux = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions.Where(d => d.Category == "ux").ToList();
        Assert.Equal(10, ux.Count);
        Assert.All(ux, def => Assert.False(string.IsNullOrWhiteSpace(def.Summary)));
        Assert.Empty(CatalogValidator.Validate(ux));
    }

    /// <summary>Trójkąt tylko przy trzech pozycjach, w których coś może przepaść albo przestać działać.</summary>
    [Fact]
    public void UxEntries_WarnOnlyWhereSomethingCanBeLost()
    {
        var warned = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions.Where(d => d.Category == "ux" && d.Warnings.Count > 0).ToList();
        Assert.Equal(new[] { "ux.file-extensions", "ux.hidden-files", "ux.taskbar-end-task" }, warned.Select(d => d.Id));
        Assert.All(warned, d => Assert.Single(d.Warnings));
    }

    [Theory]
    [InlineData("ux.classic-context-menu")]
    [InlineData("ux.taskbar-end-task")]
    public void ConvenienceItems_DocHasObservationSectionForHomeAndPro(string id)
    {
        var doc = File.ReadAllText(RepoRoot.Combine("docs", "tweaks", id + ".md"), Encoding.UTF8);
        Assert.Contains("## Obserwacja skutku", doc, StringComparison.Ordinal);
        Assert.Contains("2026-10-21", doc, StringComparison.Ordinal);
        Assert.Contains("**Home**", doc, StringComparison.Ordinal);
        Assert.Contains("**Pro**", doc, StringComparison.Ordinal);
    }

    [Fact]
    public void ClassicContextMenu_DocMentionsObservedWin32MenuWindow()
    {
        var doc = File.ReadAllText(RepoRoot.Combine("docs", "tweaks", "ux.classic-context-menu.md"), Encoding.UTF8);
        Assert.Contains("#32768", doc, StringComparison.Ordinal);
    }

    [Fact]
    public void GameDvrUser_StaysDroppedWithoutNewObservation()
    {
        // Task 4: na VM brak sprzętowego kodera, więc skutek nierozstrzygnięty; werdykt bez zmian względem C1.
        var docs = File.ReadAllText(RepoRoot.Combine("docs", "tweaks", "ux.game-dvr.md"), Encoding.UTF8);
        Assert.DoesNotContain("## Obserwacja skutku", docs, StringComparison.Ordinal);
    }
}
