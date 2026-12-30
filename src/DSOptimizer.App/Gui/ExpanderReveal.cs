using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace DSOptimizer.App.Gui;

/// <summary>
/// Rozwinięcie „Szczegółów technicznych” (klik, Enter, Spacja) przy dolnej krawędzi panelu zmieniałoby tylko strzałkę, a treść zostawałaby
/// pod krawędzią. Po ułożeniu treści panel przewija się minimalnie tak, żeby widać było nagłówek z treścią; gdy całość się nie mieści,
/// nagłówek staje u góry panelu (reguła minimalnego przewinięcia ScrollViewera).
/// </summary>
internal static class ExpanderReveal
{
    /// <summary>Margines (DIP) dookoła elementu przewijanego do widoku w panelu: pierścień fokusu <c>BrandFocusVisual</c> wystaje 3 px poza element.</summary>
    public const double Margin = 4;

    public static void OnExpanded(object sender, RoutedEventArgs e)
    {
        if (sender is not Expander expander || !ReferenceEquals(e.OriginalSource, expander))
        {
            return;
        }

        expander.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (expander.IsExpanded && expander.IsVisible && expander.ActualHeight > 0)
            {
                expander.BringIntoView(new Rect(0, -Margin, expander.ActualWidth, expander.ActualHeight + (2 * Margin)));
            }
        }));
    }
}
