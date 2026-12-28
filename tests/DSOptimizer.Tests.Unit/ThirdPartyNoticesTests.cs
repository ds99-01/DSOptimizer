using System;
using System.IO;
using DSOptimizer.Core;
using DSOptimizer.Tests.Unit.Support;
using Xunit;

namespace DSOptimizer.Tests.Unit;

public class ThirdPartyNoticesTests
{
    /// <summary>Repo jest na MPL 2.0, a część ikon pochodzi z zamkniętych programów: wyłączenie ma być w notach i w README.</summary>
    [Theory]
    [InlineData("THIRD_PARTY_NOTICES.md", "Ikony programów nie są objęte licencją MPL 2.0 tego repozytorium; prawa do nich mają ich właściciele.")]
    [InlineData("README.pl.md", "Ikony programów nie są objęte licencją MPL 2.0 tego repozytorium; prawa do nich mają ich właściciele.")]
    [InlineData("THIRD_PARTY_NOTICES_EN.md", "App icons are not covered by this repository's MPL 2.0 license; the rights to them belong to their owners.")]
    [InlineData("README.md", "App icons are not covered by this repository's MPL 2.0 license; the rights to them belong to their owners.")]
    public void AppIcons_ExcludedFromRepositoryLicense(string file, string sentence)
        => Assert.Contains(sentence, File.ReadAllText(RepoRoot.Combine(file)), StringComparison.Ordinal);

    private static string Normalize(string text) => text.Replace("\r\n", "\n").TrimEnd();

    [Fact]
    public void Text_EqualsRepoFile()
    {
        var repoText = File.ReadAllText(RepoRoot.Combine("THIRD_PARTY_NOTICES.md"));

        Assert.Equal(Normalize(repoText), Normalize(ThirdPartyNotices.Text));
    }

    [Theory]
    [InlineData("Hanken Grotesk")]
    [InlineData("WPF-UI")]
    [InlineData("CommunityToolkit.Mvvm")]
    [InlineData("Newtonsoft.Json")]
    [InlineData("PolySharp")]
    [InlineData("Octicons")]
    [InlineData("Dashboard Icons")]
    [InlineData("Costura")]
    public void Text_NamesEveryComponent(string component)
        => Assert.Contains(component, ThirdPartyNotices.Text);
}
