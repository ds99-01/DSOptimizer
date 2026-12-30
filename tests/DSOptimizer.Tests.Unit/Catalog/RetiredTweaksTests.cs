using System;
using System.IO;
using System.Linq;
using System.Text;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Unit.Support;
using Xunit;

namespace DSOptimizer.Tests.Unit.Catalog;

/// <summary>Pozycje usunięte z katalogu, które trzeba dalej umieć cofnąć po wydaniach 4.0.0–4.0.9.</summary>
public class RetiredTweaksTests
{
    [Fact]
    public void All_IsValidAlsoTogetherWithCatalog()
    {
        var catalog = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions;

        Assert.NotEmpty(RetiredTweaks.All);
        Assert.Empty(CatalogValidator.Validate(RetiredTweaks.All));
        // Razem: żadne wycofane id ani alias nie wraca do katalogu.
        Assert.Empty(CatalogValidator.Validate(catalog.Concat(RetiredTweaks.All).ToList()));
    }

    /// <summary>Ścieżka, nazwa, typ i wartości dokładnie jak w ux.json z tagu v4.0.9: tylko wtedy wpis z journala należy do tej pozycji.</summary>
    [Fact]
    public void GameDvrPolicy_IsMachinePolicyRemovedOnUndo()
    {
        var def = Assert.Single(RetiredTweaks.All);
        Assert.Equal("ux.game-dvr-policy", def.Id);
        Assert.Equal(new[] { "ux_gamedvr" }, def.Aliases);
        Assert.Equal("ux", def.Category);
        Assert.Equal(TweakKind.Tweak, def.Kind);
        Assert.Equal(TweakScope.Machine, def.Scope);
        // Ryzyko inne niż „bezpieczne” wymusza okno potwierdzenia przy cofaniu z Historii zmian.
        Assert.Equal(RiskLevel.Caution, def.Risk);
        Assert.True(def.Reversible);
        Assert.False(def.RequiresReboot);
        var entry = Assert.Single(def.Registry);
        Assert.Equal(@"HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR", entry.Path);
        Assert.Equal("AllowGameDVR", entry.Name);
        Assert.Equal(RegValue.FromDWord(0), entry.Value);
        Assert.Equal(RegValue.Absent, entry.Original);
        Assert.False(entry.DetectOnly);
    }

    /// <summary>Nic poza jedną wartością rejestru: cofnięcie nie zależy od edycji ani wersji Windows i niczego nie uruchamia.</summary>
    [Fact]
    public void All_HaveNoLimitsScriptsOrServices()
    {
        Assert.NotEmpty(RetiredTweaks.All);
        Assert.All(RetiredTweaks.All, def =>
        {
            Assert.Null(def.Editions);
            Assert.Null(def.MinBuild);
            Assert.Null(def.MaxBuild);
            Assert.Empty(def.Conflicts);
            Assert.Empty(def.Services);
            Assert.Null(def.Script);
            Assert.Null(def.Launch);
            Assert.Null(def.Handler);
        });
    }

    [Theory]
    [InlineData("ux.game-dvr-policy")]
    [InlineData("UX.Game-DVR-Policy")]
    [InlineData("ux_gamedvr")]
    [InlineData("UX_GAMEDVR")]
    public void Find_ByIdOrAlias(string id) => Assert.Equal("ux.game-dvr-policy", RetiredTweaks.Find(id)?.Id);

    [Theory]
    [InlineData("ux.game-dvr")]
    [InlineData("ux.menu-delay")]
    [InlineData("")]
    public void Find_Unknown_Null(string id) => Assert.Null(RetiredTweaks.Find(id));

    [Fact]
    public void Texts_FollowLanguage()
    {
        var polish = Assert.Single(RetiredTweaks.All);
        Assert.Equal("Zablokuj nagrywanie i transmisję gier na całym komputerze", polish.Title);
        Assert.Equal("Tej pozycji nie ma już w programie, bo według Microsoftu działa tylko w Windows 10. Zastosowaną zmianę nadal możesz cofnąć.", polish.Summary);
        using (L.Use(UiLanguage.English))
        {
            var english = Assert.Single(RetiredTweaks.All);
            Assert.Equal("Block game recording and broadcasting on the whole computer", english.Title);
            Assert.Equal("This item is no longer in the program because Microsoft says it only works on Windows 10. You can still undo the change.", english.Summary);
        }
    }

    [Fact]
    public void Docs_StayWithRetiredVerdict()
    {
        Assert.NotEmpty(RetiredTweaks.All);
        Assert.All(RetiredTweaks.All, def =>
        {
            var polish = Doc("docs", "tweaks", def.Id + ".md");
            Assert.Contains("(wycofana z programu)", polish, StringComparison.Ordinal);
            Assert.Contains("Nie ma w programie od wersji", polish, StringComparison.Ordinal);
            Assert.Contains("--undo " + def.Id, polish, StringComparison.Ordinal);
            var english = Doc("docs", "en", "tweaks", def.Id + ".md");
            Assert.Contains("(no longer in the program)", english, StringComparison.Ordinal);
            Assert.Contains("--undo " + def.Id, english, StringComparison.Ordinal);
        });
    }

    /// <summary>Egzekwowania polityki nie sprawdzono, a Microsoft opisuje ją tylko dla Windows 10: dokument mówi to wprost.</summary>
    [Fact]
    public void GameDvrPolicy_DocSaysEffectIsNotConfirmed()
    {
        var doc = Doc("docs", "tweaks", "ux.game-dvr-policy.md");
        Assert.Contains("„The policy is only enforced in Windows 10 for desktop”", doc, StringComparison.Ordinal);
        Assert.Contains("**Nie testowano**, czy polityka jest egzekwowana na 26H2 Home/Pro", doc, StringComparison.Ordinal);
    }

    /// <summary>Cofnięcie bez historii zdejmuje też cudzą politykę: użytkownik ma to przeczytać przed użyciem polecenia.</summary>
    [Fact]
    public void GameDvrPolicy_DocWarnsAboutUndoWithoutHistory()
    {
        Assert.Contains(
            "Bez wpisu w historii `--undo` usuwa wartość `AllowGameDVR`, także gdy ustawił ją ktoś inny.",
            Doc("docs", "tweaks", "ux.game-dvr-policy.md"),
            StringComparison.Ordinal);
        Assert.Contains(
            "Without a history entry, `--undo` deletes the `AllowGameDVR` value even if someone else set it.",
            Doc("docs", "en", "tweaks", "ux.game-dvr-policy.md"),
            StringComparison.Ordinal);
    }

    private static string Doc(params string[] parts) => File.ReadAllText(RepoRoot.Combine(parts), Encoding.UTF8);
}
