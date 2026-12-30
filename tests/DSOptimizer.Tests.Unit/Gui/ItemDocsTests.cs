using System;
using System.IO;
using System.Linq;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Localization;
using DSOptimizer.Tests.Unit.Support;
using Xunit;

namespace DSOptimizer.Tests.Unit.Gui;

public class ItemDocsTests
{
    private const string Root = "https://github.com/ds99-01/DSOptimizer/blob/main/docs/";

    [Fact]
    public void Url_FollowsLanguage()
    {
        Assert.Equal(Root + "tweaks/privacy.diagtrack.md", ItemDocs.Url("privacy.diagtrack", UiLanguage.Polish));
        Assert.Equal(Root + "en/tweaks/privacy.diagtrack.md", ItemDocs.Url("privacy.diagtrack", UiLanguage.English));
        Assert.Throws<ArgumentNullException>(() => ItemDocs.Url(null!, UiLanguage.Polish));
    }

    /// <summary>GitHub rozróżnia wielkość liter w ścieżce, a dysk Windows nie, więc nazwa pliku jest porównywana znak w znak z listą folderu.</summary>
    [Theory]
    [InlineData(UiLanguage.Polish, "tweaks")]
    [InlineData(UiLanguage.English, "en/tweaks")]
    public void EveryBuiltInItem_HasAllowedUrlAndFile(UiLanguage language, string folder)
    {
        var files = Directory.GetFiles(RepoRoot.Combine(new[] { "docs" }.Concat(folder.Split('/')).ToArray()), "*.md").Select(Path.GetFileName).ToList();
        var ids = CatalogLoader.Load(BuiltInCatalog.Sources).Definitions.Select(d => d.Id).ToList();

        Assert.NotEmpty(ids);
        Assert.All(ids, id =>
        {
            var url = ItemDocs.Url(id, language);
            Assert.True(ExternalLinkPolicy.IsAllowed(url), url);
            Assert.StartsWith(Root + folder + "/", url, StringComparison.Ordinal);
            Assert.Contains(url.Substring((Root + folder + "/").Length), files);
        });
    }

    [Theory]
    [InlineData(Root + "tweaks/../privacy.diagtrack.md")]
    [InlineData(Root + "tweaks/privacy.diagtrack/../x.y.md")]
    [InlineData(Root + "tweaks/..md")]
    [InlineData(Root + "tweaks/%2e%2e/privacy.diagtrack.md")]
    [InlineData(Root + "tweaks/Privacy.diagtrack.md")]
    [InlineData(Root + "tweaks/privacy.diagtrack.MD")]
    [InlineData(Root + "tweaks/privacy.diagtrack .md")]
    [InlineData(Root + "tweaks/privacy.diagtrack.md ")]
    [InlineData(" " + Root + "tweaks/privacy.diagtrack.md")]
    [InlineData(Root + "tweaks/privacy.diagtrack.md?x")]
    [InlineData(Root + "tweaks/privacy.diagtrack.md#x")]
    [InlineData(Root + "tweaks/privacy.diagtrack.md\n")]
    [InlineData(Root + "tweaks/privacy.diagtrack.md\" /x")]
    [InlineData(Root + "tweaks/privacy.diagtrack.md/x")]
    [InlineData(Root + "tweaks/privacy.diagtrack")]
    [InlineData(Root + "tweaks/privacy.md")]
    [InlineData(Root + "tweaks/README.md")]
    [InlineData(Root + "tweaks/")]
    [InlineData(Root + "de/tweaks/privacy.diagtrack.md")]
    [InlineData(Root + "apps/privacy.diagtrack.md")]
    [InlineData("https://github.com/ds99-02/DSOptimizer/blob/main/docs/tweaks/privacy.diagtrack.md")]
    [InlineData("https://github.com/ds99-01/Inne/blob/main/docs/tweaks/privacy.diagtrack.md")]
    [InlineData("https://github.com/ds99-01/DSOptimizer/blob/dev/docs/tweaks/privacy.diagtrack.md")]
    [InlineData("https://github.com/ds99-01/DSOptimizer/raw/main/docs/tweaks/privacy.diagtrack.md")]
    [InlineData("http://github.com/ds99-01/DSOptimizer/blob/main/docs/tweaks/privacy.diagtrack.md")]
    [InlineData("HTTPS://github.com/ds99-01/DSOptimizer/blob/main/docs/tweaks/privacy.diagtrack.md")]
    [InlineData("https://githubXcom/ds99-01/DSOptimizer/blob/main/docs/tweaks/privacy.diagtrack.md")]
    [InlineData("https://zly.example/" + Root + "tweaks/privacy.diagtrack.md")]
    [InlineData("")]
    [InlineData(null)]
    public void OtherAddresses_AreRefused(string? url)
    {
        Assert.False(ItemDocs.IsAllowed(url));
        Assert.False(ExternalLinkPolicy.IsAllowed(url));
    }

    [Theory]
    [InlineData("../../x.y")]
    [InlineData("privacy.diagtrack\n")]
    [InlineData("Privacy.DiagTrack")]
    [InlineData("")]
    public void Url_FromInvalidId_IsRefused(string id)
        => Assert.False(ExternalLinkPolicy.IsAllowed(ItemDocs.Url(id, UiLanguage.Polish)));
}
