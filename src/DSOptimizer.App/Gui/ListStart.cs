using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DSOptimizer.App.Gui;

/// <summary>
/// Nowa zawartość listy zaczyna się od góry. Po podmianie <c>ItemsSource</c> WPF zostawia przewinięcie poprzedniej zawartości, więc
/// kolejna kategoria otwierała się w środku. Model strony zwiększa numer (<c>ListVersion</c>) tylko przy zmianie kategorii, grupy albo
/// widoku i przy wyszukiwaniu; zaznaczenie, odczyt i praca w tle go nie zmieniają, więc nie przewijają.
/// </summary>
public static class ListStart
{
    public static readonly DependencyProperty VersionProperty = DependencyProperty.RegisterAttached(
        "Version", typeof(int), typeof(ListStart), new PropertyMetadata(0, OnVersionChanged));

    public static int GetVersion(DependencyObject element) => (int)element.GetValue(VersionProperty);

    public static void SetVersion(DependencyObject element, int value) => element.SetValue(VersionProperty, value);

    /// <summary>ScrollViewer wykonuje przewinięcie przy najbliższym układzie, czyli już z nową zawartością. Lista jeszcze bez szablonu stoi na górze.</summary>
    private static void OnVersionChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is ListBox list && VisualTreeHelper.GetChildrenCount(list) > 0 && VisualTreeHelper.GetChild(list, 0) is ScrollViewer viewer)
        {
            viewer.ScrollToTop();
        }
    }
}