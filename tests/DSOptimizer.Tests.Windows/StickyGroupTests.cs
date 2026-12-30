using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using DSOptimizer.App.Gui;
using DSOptimizer.App.ViewModels;
using DSOptimizer.Tests.Windows.Support;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>Stały nagłówek nad listą pokazuje grupę, która jest teraz na górze widoku, a nie zawsze pierwszą.</summary>
[Trait("Category", "Windows")]
public class StickyGroupTests
{
    private const double ViewHeight = 60;

    [Fact]
    public void Current_FollowsScroll() => WithPrivacyList((list, _) =>
    {
        var viewer = Viewer(list);
        Assert.Equal("start", Key(list));

        var groups = Groups(viewer).ToList();
        Assert.Equal(new[] { "start", "ads", "telemetry", "ai" }, groups.Select(group => ((ListGroupViewModel)((CollectionViewGroup)group.DataContext).Name).Key));
        viewer.ScrollToVerticalOffset(groups[0].ActualHeight + groups[1].ActualHeight);
        Layout(list);
        Assert.Equal("telemetry", Key(list));

        viewer.ScrollToTop();
        Layout(list);
        Assert.Equal("start", Key(list));
    });

    [Fact]
    public void Current_FollowsContent_AndChangesOnlyWithGroup() => WithPrivacyList((list, vm) =>
    {
        var changes = 0;
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(StickyGroup.CurrentProperty, typeof(ListBox)).AddValueChanged(list, (_, _) => changes++);

        Viewer(list).ScrollToVerticalOffset(5);
        Layout(list);
        Assert.Equal(0, changes);

        list.ItemsSource = vm.Categories.Single(category => category.Id == "perf").ItemsView;
        Layout(list);
        Assert.Equal(new ListSection(ItemViewModel.SettingsSection, null), StickyGroup.GetCurrent(list));

        list.ItemsSource = null;
        Layout(list);
        Assert.Null(StickyGroup.GetCurrent(list));
        Assert.Equal(2, changes);
    });

    [Fact]
    public void Current_NotTracked_StaysAsItWas() => WithPrivacyList((list, _) =>
    {
        StickyGroup.SetIsTracked(list, false);

        Viewer(list).ScrollToEnd();
        Layout(list);

        Assert.Equal("start", Key(list));
    });

    private static void WithPrivacyList(Action<ListBox, MainViewModel> body) => MainViewModelTests.RunOnSta(() =>
    {
        using var temp = new TempDirectory();
        var vm = MainViewModelTests.Create(temp);
        var tokens = (ResourceDictionary)Application.LoadComponent(new Uri("/DSOptimizer;component/Themes/Tokens.xaml", UriKind.Relative));
        var list = new ListBox { Style = (Style)tokens["ItemListBox"], ItemsSource = vm.Categories.Single(category => category.Id == "privacy").ItemsView };
        list.GroupStyle.Add(new GroupStyle());
        StickyGroup.SetIsTracked(list, true);
        Layout(list);
        Assert.False(Viewer(list).CanContentScroll);
        body(list, vm);
    });

    private static string? Key(ListBox list) => (StickyGroup.GetCurrent(list) as ListGroupViewModel)?.Key;

    private static ScrollViewer Viewer(ListBox list) => Assert.IsType<ScrollViewer>(VisualTreeHelper.GetChild(list, 0));

    private static IEnumerable<GroupItem> Groups(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            foreach (var group in child is GroupItem item ? new[] { item } : Groups(child))
            {
                yield return group;
            }
        }
    }

    private static void Layout(ListBox list)
    {
        list.Measure(new Size(420, ViewHeight));
        list.Arrange(new Rect(0, 0, 420, ViewHeight));
        list.UpdateLayout();
    }
}
