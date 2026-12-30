using System;
using System.Text.RegularExpressions;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Localization;

namespace DSOptimizer.Core.Gui;

/// <summary>Adres „Pełnego opisu” pozycji: plik z <c>docs/tweaks</c> albo <c>docs/en/tweaks</c> na gałęzi main repozytorium programu.</summary>
public static class ItemDocs
{
    private const string DocsRoot = ProductInfo.RepositoryUrl + "/blob/main/docs/";

    /// <summary>Stały początek, id według wzorca walidatora i „.md”. Kotwice <c>\A…\z</c>: <c>$</c> przepuściłby znak nowego wiersza na końcu.</summary>
    private static readonly Regex Allowed = new(
        @"\A" + Regex.Escape(DocsRoot) + "(?:en/)?tweaks/" + CatalogValidator.IdBody + @"\.md\z",
        RegexOptions.CultureInvariant);

    /// <summary>Adres opisu w języku programu. Id spoza wzorca daje adres, który <see cref="IsAllowed"/> odrzuca.</summary>
    public static string Url(string id, UiLanguage language)
    {
        if (id is null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        return DocsRoot + (language == UiLanguage.Polish ? "tweaks/" : "en/tweaks/") + id + ".md";
    }

    public static bool IsAllowed(string? url) => url is not null && Allowed.IsMatch(url);
}
