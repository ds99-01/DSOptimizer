using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using DSOptimizer.Core.Gui;

namespace DSOptimizer.App.Gui;

/// <summary>
/// Grupa, która jest teraz na górze przewijanej listy (<see cref="CurrentProperty"/> = nazwa grupy z widoku), dla stałego nagłówka nad listą.
/// Liczona po każdym układzie śledzonej listy (przewinięcie, filtr, zmiana strony) z położenia nagłówków, zmieniana tylko przy zmianie grupy.
/// </summary>
public static class StickyGroup
{
    public static readonly DependencyProperty IsTrackedProperty = DependencyProperty.RegisterAttached(
        "IsTracked", typeof(bool), typeof(StickyGroup), new PropertyMetadata(false, OnIsTrackedChanged));

    private static readonly DependencyPropertyKey CurrentPropertyKey = DependencyProperty.RegisterAttachedReadOnly(
        "Current", typeof(object), typeof(StickyGroup), new PropertyMetadata(null));

    public static readonly DependencyProperty CurrentProperty = CurrentPropertyKey.DependencyProperty;

    /// <summary>Obsługa <see cref="UIElement.LayoutUpdated"/> danej listy: zdarzenie nie podaje nadawcy, a odpięcie wymaga tego samego delegata.</summary>
    private static readonly DependencyProperty HandlerProperty = DependencyProperty.RegisterAttached(
        "Handler", typeof(EventHandler), typeof(StickyGroup), new PropertyMetadata(null));

    public static bool GetIsTracked(DependencyObject element) => (bool)element.GetValue(IsTrackedProperty);

    public static void SetIsTracked(DependencyObject element, bool value) => element.SetValue(IsTrackedProperty, value);

    public static object? GetCurrent(DependencyObject element) => element.GetValue(CurrentProperty);

    private static void OnIsTrackedChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not ListBox list)
        {
            return;
        }

        if (list.GetValue(HandlerProperty) is EventHandler old)
        {
            list.LayoutUpdated -= old;
            list.ClearValue(HandlerProperty);
        }

        if ((bool)e.NewValue)
        {
            EventHandler handler = (_, _) => Update(list);
            list.SetValue(HandlerProperty, handler);
            list.LayoutUpdated += handler;
        }
    }

    private static void Update(ListBox list)
    {
        if (VisualTreeHelper.GetChildrenCount(list) == 0 || VisualTreeHelper.GetChild(list, 0) is not ScrollViewer viewer)
        {
            return;
        }

        var groups = Groups(viewer).ToList();
        var index = GuiLayout.TopGroupIndex(groups.Select(group => group.TranslatePoint(new Point(0, 0), viewer).Y).ToList());
        var current = index < 0 ? null : (groups[index].DataContext as CollectionViewGroup)?.Name;
        if (!Equals(GetCurrent(list), current))
        {
            list.SetValue(CurrentPropertyKey, current);
        }
    }

    /// <summary>Grupy listy od góry; bez wchodzenia w ich wiersze i w wiersze listy bez grup.</summary>
    private static IEnumerable<GroupItem> Groups(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is GroupItem group)
            {
                yield return group;
            }
            else if (child is not ListBoxItem)
            {
                foreach (var nested in Groups(child))
                {
                    yield return nested;
                }
            }
        }
    }
}
