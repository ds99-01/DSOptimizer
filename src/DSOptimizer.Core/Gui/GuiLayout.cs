using System;
using System.Collections.Generic;

namespace DSOptimizer.Core.Gui;

/// <summary>Prostokąt w DIP (lewy górny róg i rozmiar).</summary>
public readonly record struct LayoutRect(double Left, double Top, double Width, double Height);

/// <summary>Reguły geometrii okna, kolumny szczegółów i dziennika (wszystko w DIP).</summary>
public static class GuiLayout
{
    public const double MaxWidth = 1600;
    public const double MaxHeight = 1000;
    public const double MinWidth = 800;
    public const double MinHeight = 520;
    public const double WorkAreaShare = 0.9;

    /// <summary>
    /// Pełne menu: mieści „Bezpieczeństwo i szyfrowanie” pogrubione z licznikiem dwucyfrowym obok ikony 20 px. Segoe UI
    /// SemiBold 14 px: 187 (Display 100%) + licznik „88/88” 33 + ikona i odstępy 72 = 292. Wartość 304 jest wyliczona
    /// dla szerszego kroju (298) i zostaje. Pilnuje tego NavMenuWidthTests (Tests.Windows).
    /// </summary>
    public const double NavFullWidth = 304;

    /// <summary>Menu zwinięte do samych ikon (ikona 20 px wyśrodkowana, nazwa w podpowiedzi).</summary>
    public const double NavCompactWidth = 56;

    /// <summary>Poniżej tej szerokości okna menu zwija się do ikon (okno startowe na ekranie 1024×768 ma ok. 922 px).</summary>
    public const double NavCompactBelow = 1100;

    public const double NavRowHeight = 34;
    public const double NavSeparatorHeight = 13;
    public const double NavListTop = 10;
    public const double NavPinnedHeight = 53;
    public const double BrandBarHeight = 44;

    /// <summary>Najmniejsza czytelna szerokość wyszukiwarki obok list „Pokaż” i „Ryzyko” (wariant b).</summary>
    public const double SearchMinWidth = 170;

    /// <summary>Odstęp między wyszukiwarką a listami, gdy stoją w jednym wierszu.</summary>
    public const double SearchFiltersGap = 14;

    /// <summary>Odstęp nad listami, gdy zeszły do drugiego wiersza pod wyszukiwarką.</summary>
    public const double SearchFiltersRowGap = 8;

    /// <summary>Wysokość dziennika zwiniętego do jednego paska (Dziennik, ostatnia linia, licznik, kopiowanie, rozwinięcie).</summary>
    public const double LogCollapsedHeight = 36;

    private const double DetailMin = 280;
    private const double DetailMax = 420;
    private const double DetailNarrowMin = 240;
    private const double ListMin = 360;
    private const double LogMin = 146;
    private const double LogMax = 240;

    /// <summary>Startowy rozmiar okna: 90% obszaru roboczego w granicach min/max, nigdy większy niż obszar; wyśrodkowany.</summary>
    public static LayoutRect InitialBounds(LayoutRect workArea)
    {
        if (workArea.Width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workArea), "Szerokość obszaru roboczego musi być dodatnia.");
        }

        if (workArea.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(workArea), "Wysokość obszaru roboczego musi być dodatnia.");
        }

        var width = Fit(workArea.Width, MinWidth, MaxWidth);
        var height = Fit(workArea.Height, MinHeight, MaxHeight);
        return new LayoutRect(
            workArea.Left + ((workArea.Width - width) / 2),
            workArea.Top + ((workArea.Height - height) / 2),
            width,
            height);
    }

    /// <summary>
    /// Górna krawędź okna potwierdzenia po zmianie wysokości: środek zostaje w miejscu, ale okno nie wychodzi poza obszar roboczy, bo na dole
    /// ma przyciski. Okno wyższe od obszaru zaczyna się u jego góry.
    /// </summary>
    public static double DialogTop(double top, double previousHeight, double height, LayoutRect workArea)
    {
        var centered = top + ((previousHeight - height) / 2);
        return Math.Max(workArea.Top, Math.Min(centered, workArea.Top + workArea.Height - height));
    }

    /// <summary>
    /// Obszar roboczy monitora z pikseli Win32 na DIP. <paramref name="scaleX"/> i <paramref name="scaleY"/> to DIP na piksel okna, które na tym
    /// monitorze stoi (przy skali 150% = 1/1,5); współrzędne monitora na lewo od głównego albo nad nim są ujemne.
    /// </summary>
    public static LayoutRect WorkAreaInDip(int left, int top, int right, int bottom, double scaleX, double scaleY)
        => new(left * scaleX, top * scaleY, (right - left) * scaleX, (bottom - top) * scaleY);

    /// <summary>
    /// Szerokość kolumny szczegółów: 1/3 treści w granicach 280–420. Przy wąskiej treści (np. ekran 1024×768) szczegóły
    /// ustępują liście, żeby kolumna listy (z odstępem przed szczegółami) miała 360, ale nie schodzą poniżej 240.
    /// </summary>
    public static double DetailColumnWidth(double contentWidth)
    {
        var regular = Math.Min(DetailMax, Math.Max(DetailMin, contentWidth / 3));
        return contentWidth - regular >= ListMin
            ? regular
            : Math.Max(DetailNarrowMin, contentWidth - ListMin);
    }

    /// <summary>Czy lewe menu ma być zwinięte do ikon przy danej szerokości okna (na żywo, przy każdej zmianie rozmiaru).</summary>
    public static bool IsNavCompact(double windowWidth) => windowWidth < NavCompactBelow;

    /// <summary>Szerokość kolumny menu przy danej szerokości okna: 56 (zwinięte) albo 304 (pełne).</summary>
    public static double NavWidth(double windowWidth) => IsNavCompact(windowWidth) ? NavCompactWidth : NavFullWidth;

    /// <summary>
    /// Czy listy „Pokaż” i „Ryzyko” (z etykietami, razem <paramref name="filtersWidth"/>) schodzą do drugiego wiersza pod wyszukiwarkę:
    /// tak, gdy obok nich wyszukiwarka miałaby mniej niż <see cref="SearchMinWidth"/>. Liczone z szerokości list, nie z bieżącej szerokości
    /// wyszukiwarki, więc układ nie przeskakuje tam i z powrotem.
    /// </summary>
    public static bool SearchFiltersWrap(double rowWidth, double filtersWidth)
        => rowWidth - SearchFiltersGap - filtersWidth < SearchMinWidth;

    /// <summary>
    /// Grupa pokazywana w stałym nagłówku nad listą: ostatnia, której góra leży najwyżej 1 DIP pod górną krawędzią widoku (grupa dojechała do
    /// krawędzi albo jest już pod nagłówkiem); gdy żadna, pierwsza; pusta lista = −1. <paramref name="groupTops"/> rosną, liczone od góry widoku.
    /// </summary>
    public static int TopGroupIndex(IReadOnlyList<double> groupTops)
    {
        if (groupTops is null)
        {
            throw new ArgumentNullException(nameof(groupTops));
        }

        for (var i = groupTops.Count - 1; i >= 0; i--)
        {
            if (groupTops[i] <= 1)
            {
                return i;
            }
        }

        return groupTops.Count == 0 ? -1 : 0;
    }

    /// <summary>Startowa wysokość dziennika: 20% okna w granicach 146–240.</summary>
    public static double InitialLogHeight(double windowHeight) =>
        Math.Min(LogMax, Math.Max(LogMin, windowHeight * 0.2));

    /// <summary>Maksymalna wysokość dziennika: połowa okna, nie mniej niż 146.</summary>
    public static double MaxLogHeight(double windowHeight) =>
        Math.Max(LogMin, windowHeight / 2);

    /// <summary>Wysokość pełnego menu: pasek marki, góra listy, wiersze stron, linie grup i przypięte „Ustawienia”.</summary>
    public static double NavMenuHeight(int pages, int separators)
    {
        if (pages < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pages), "Liczba stron nie może być ujemna.");
        }

        if (separators < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(separators), "Liczba linii nie może być ujemna.");
        }

        return BrandBarHeight + NavListTop + (pages * NavRowHeight) + (separators * NavSeparatorHeight) + NavPinnedHeight;
    }

    private static double Fit(double available, double min, double max) =>
        Math.Min(available, Math.Max(min, Math.Min(max, available * WorkAreaShare)));
}
