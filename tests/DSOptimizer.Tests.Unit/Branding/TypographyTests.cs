using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using DSOptimizer.Tests.Unit.Support;
using Xunit;

namespace DSOptimizer.Tests.Unit.Branding;

/// <summary>
/// Zasady tekstu okna: systemowy Segoe UI, całe rozmiary (TextFormattingMode=Display i tak zaokrągla ułamki), bez grubości 500,
/// której Segoe UI nie ma. Krój znaku „DŚO” leży tylko w <c>tools\brand</c>, w programie są same kontury liter.
/// </summary>
public class TypographyTests
{
    private const string IconFont = "{StaticResource CaptionIconFont}";

    [Fact]
    public void FontSizes_AreWholeNumbers()
    {
        var fractional = FontSizes().Where(size => !int.TryParse(size.Value, NumberStyles.None, CultureInfo.InvariantCulture, out _)).ToList();

        Assert.True(fractional.Count == 0, "Rozmiar inny niż liczba całkowita: " + string.Join("; ", fractional));
    }

    /// <summary>Najmniejszy tekst ma 12; 10 i 11 tylko dla znaków z czcionki ikon (strzałki, krzyżyk).</summary>
    [Fact]
    public void FontSizes_BelowThirteen_AreTwelveOrIconGlyphs()
    {
        var tooSmall = FontSizes()
            .Where(size => double.Parse(size.Value, CultureInfo.InvariantCulture) < 13)
            .Where(size => size.Value != "12" && !(size.Value is "10" or "11" && size.IsIconGlyph))
            .ToList();

        Assert.True(tooSmall.Count == 0, "Za mały tekst: " + string.Join("; ", tooSmall));
    }

    [Fact]
    public void FontWeights_HaveNoMedium()
    {
        var medium = Values("FontWeight").Where(weight => weight.Value is "Medium" or "500").ToList();

        Assert.True(medium.Count == 0, "Segoe UI nie ma grubości Medium: " + string.Join("; ", medium));
    }

    [Theory]
    [InlineData("BrandFont")]
    [InlineData("ContentControlThemeFontFamily")]
    public void WindowFont_IsSystemSegoeUi(string key)
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        var tokens = XDocument.Load(RepoRoot.Combine("src", "DSOptimizer.App", "Themes", "Tokens.xaml"));

        var font = Assert.Single(tokens.Descendants(), element => element.Name.LocalName == "FontFamily" && (string?)element.Attribute(x + "Key") == key);
        Assert.Equal("Segoe UI", font.Value.Trim());
    }

    [Fact]
    public void BrandFontFile_IsOnlyInBrandTools()
    {
        var app = SourceFiles("*.ttf").Select(Relative).ToList();

        Assert.True(app.Count == 0, "Krój w plikach programu: " + string.Join("; ", app));
        Assert.True(File.Exists(RepoRoot.Combine("tools", "brand", "HankenGrotesk-Bold.ttf")), "Brak tools\\brand\\HankenGrotesk-Bold.ttf");
        Assert.True(File.Exists(RepoRoot.Combine("tools", "brand", "OFL.txt")), "Brak tools\\brand\\OFL.txt");
    }

    private static List<XamlValue> FontSizes()
    {
        var sizes = Values("FontSize");
        // Pusty wynik znaczyłby, że test niczego nie sprawdza.
        Assert.True(sizes.Count > 50, $"Znaleziono tylko {sizes.Count} rozmiarów tekstu w XAML.");
        return sizes;
    }

    /// <summary>Wartości właściwości z atrybutów (także dołączonych, np. <c>TextElement.FontSize</c>) i z <c>Setter</c>.</summary>
    private static List<XamlValue> Values(string property)
    {
        var values = new List<XamlValue>();
        foreach (var path in SourceFiles("*.xaml"))
        {
            foreach (var element in XDocument.Load(path, LoadOptions.SetLineInfo).Descendants())
            {
                foreach (var attribute in element.Attributes().Where(attribute => IsProperty(attribute.Name.LocalName, property)))
                {
                    values.Add(new XamlValue(Relative(path), LineOf(element), attribute.Value, (string?)element.Attribute("FontFamily") == IconFont));
                }

                if (element.Name.LocalName == "Setter" && IsProperty((string?)element.Attribute("Property"), property))
                {
                    var value = (string?)element.Attribute("Value") ?? element.Value.Trim();
                    values.Add(new XamlValue(Relative(path), LineOf(element), value, SetsIconFont(element)));
                }
            }
        }

        return values;
    }

    private static bool IsProperty(string? name, string property)
        => name is not null && (name == property || name.EndsWith("." + property, StringComparison.Ordinal));

    /// <summary>Styl, w którym leży <paramref name="setter"/>, ustawia też czcionkę ikon.</summary>
    private static bool SetsIconFont(XElement setter)
        => setter.Parent is { } style && style.Elements().Any(sibling => IsProperty((string?)sibling.Attribute("Property"), "FontFamily") && (string?)sibling.Attribute("Value") == IconFont);

    private static int LineOf(XElement element) => ((System.Xml.IXmlLineInfo)element).LineNumber;

    private static IEnumerable<string> SourceFiles(string pattern)
        => Directory.EnumerateFiles(RepoRoot.Combine("src", "DSOptimizer.App"), pattern, SearchOption.AllDirectories)
            .Where(path => !Relative(path).Split('\\').Any(part => part is "bin" or "obj"));

    private static string Relative(string path) => path.Substring(RepoRoot.Combine("src", "DSOptimizer.App").Length + 1);

    private sealed record XamlValue(string File, int Line, string Value, bool IsIconGlyph)
    {
        public override string ToString() => $"{File}:{Line} = {Value}";
    }
}
