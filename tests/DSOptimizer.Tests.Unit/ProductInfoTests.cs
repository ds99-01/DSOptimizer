using System.IO;
using DSOptimizer.Core;
using DSOptimizer.Core.Localization;
using DSOptimizer.Tests.Unit.Support;
using Xunit;

namespace DSOptimizer.Tests.Unit;

public class ProductInfoTests
{
    [Fact]
    public void Version_ComesFromAssembly()
        => Assert.Equal("4.0.9", ProductInfo.Version);

    [Fact]
    public void EditionText_PolishAndEnglish()
    {
        using (L.Use(UiLanguage.Polish))
        {
            Assert.Equal("Wersja na 2027 rok", ProductInfo.EditionText);
        }

        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("2027 edition", ProductInfo.EditionText);
        }
    }

    /// <summary>Zwykły build (bez <c>DsoPreview</c>) nie nosi oznaczenia wersji próbnej.</summary>
    [Fact]
    public void DisplayVersion_WithoutPreviewMetadata_IsVersionOnly()
    {
        Assert.Null(ProductInfo.PreviewNumber);
        Assert.Equal(ProductInfo.Version, ProductInfo.DisplayVersion);
    }

    [Fact]
    public void DisplayVersion_Preview_PolishAndEnglish()
    {
        using (L.Use(UiLanguage.Polish))
        {
            Assert.Equal("4.0.9 (próbna 1)", ProductInfo.FormatDisplayVersion("4.0.9", "1"));
        }

        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("4.0.9 (preview 1)", ProductInfo.FormatDisplayVersion("4.0.9", "1"));
        }
    }

    [Theory]
    [InlineData("README.md", "**2027 edition.** Tested on Windows 11 26H2.")]
    [InlineData("README.pl.md", "**Wersja na 2027 rok.** Sprawdzona na Windows 11 26H2.")]
    public void Readme_HasEditionLine(string file, string line)
        => Assert.Contains(line, File.ReadAllLines(RepoRoot.Combine(file)));

    [Fact]
    public void Author_Constants()
    {
        Assert.Equal("Dawid Świeboda", ProductInfo.AuthorName);
        Assert.Equal("https://github.com/ds99-01/DSOptimizer", ProductInfo.RepositoryUrl);
        Assert.Equal("github.com/ds99-01/DSOptimizer", ProductInfo.RepositoryUrlText);
    }

    [Fact]
    public void SupportUrl_Polish_IsBuyCoffee()
        => Assert.Equal("https://buycoffee.to/dsoptimizer", ProductInfo.SupportUrl(UiLanguage.Polish));

    [Fact]
    public void SupportUrl_English_IsGitHubSponsors()
        => Assert.Equal("https://github.com/sponsors/ds99-01", ProductInfo.SupportUrl(UiLanguage.English));

    [Fact]
    public void License_Constants()
    {
        Assert.Equal("Mozilla Public License 2.0", ProductInfo.LicenseName);
        Assert.Equal(
            "Nazwa DSOptimizer i znak DŚO nie są objęte licencją MPL 2.0; przerobione wersje muszą nosić inną nazwę.",
            ProductInfo.TrademarkNotice);
    }
}
