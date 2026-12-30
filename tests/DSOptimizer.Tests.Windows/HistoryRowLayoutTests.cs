using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;
using DSOptimizer.App.ViewModels;
using DSOptimizer.Core.Gui;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>Druga linia wpisu na stronie „Historia zmian”: w wąskiej kolumnie zawija się zamiast ucinać, a krótka nie zmienia wysokości wiersza.</summary>
[Trait("Category", "Windows")]
public class HistoryRowLayoutTests
{
    // Szerokość listy w oknie 1229 px (menu pełne) i w oknie 1600 px.
    private const double Narrow = 559;
    private const double Wide = 800;

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Fact]
    public void SecondLine_WrapsOnlyWhenItDoesNotFit() => MainViewModelTests.RunOnSta(() =>
    {
        var retired = Entry("Eksplorator i wygoda", "Tej pozycji nie ma już w programie.");
        var ordinary = Entry("Naprawy", null);

        var oneLine = SecondLineHeight(ordinary, Wide);
        Assert.Equal(oneLine, SecondLineHeight(retired, Wide));
        Assert.Equal(oneLine, SecondLineHeight(ordinary, Narrow));
        Assert.Equal(2 * oneLine, SecondLineHeight(retired, Narrow), 1);
    });

    private static HistoryRowViewModel Entry(string category, string? retiredNote)
        => new(new HistoryEntry(
            Guid.NewGuid(), "test.item", "Pozycja", true, category, DateTimeOffset.UtcNow, HistoryText.WholeComputer, HistoryState.Active,
            Array.Empty<HistoryEvent>(), true, null, RetiredNote: retiredNote));

    private static double SecondLineHeight(HistoryRowViewModel row, double width)
    {
        var list = LoadList(row, width);
        return Descendants(list).OfType<TextBlock>().Single(text => text.Text == row.KindText).ActualHeight;
    }

    /// <summary>Lista z prawdziwymi zasobami strony (szablon wiersza i style komórek); całego widoku nie da się tu utworzyć bez zasobów aplikacji.</summary>
    private static ListBox LoadList(HistoryRowViewModel row, double width)
    {
        var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "DSOptimizer.sln")))
        {
            directory = directory.Parent;
        }

        var view = XDocument.Load(Path.Combine(directory.FullName, "src", "DSOptimizer.App", "Views", "HistoryView.xaml")).Root!;
        XNamespace ui = view.GetDefaultNamespace();
        // Pierwsze użycie Application rejestruje schemat pack:, którego wymaga Source niżej.
        Assert.IsType<ResourceDictionary>(Application.LoadComponent(new Uri("/DSOptimizer;component/Themes/Tokens.xaml", UriKind.Relative)));
        XElement Dictionary(string file) => new(ui + "ResourceDictionary", new XAttribute("Source", $"pack://application:,,,/DSOptimizer;component/Themes/{file}"));
        var host = new XElement(
            ui + "Grid",
            view.Attributes().Where(attribute => attribute.IsNamespaceDeclaration),
            new XElement(
                ui + "Grid.Resources",
                new XElement(
                    ui + "ResourceDictionary",
                    new XElement(ui + "ResourceDictionary.MergedDictionaries", Dictionary("Tokens.xaml"), Dictionary("Icons.xaml")),
                    view.Element(ui + "UserControl.Resources")!.Elements())),
            new XElement(
                ui + "ListBox",
                new XAttribute("Style", "{StaticResource HistoryListBox}"),
                new XAttribute("ItemTemplate", "{StaticResource HistoryRowTemplate}")));
        Assert.Contains(host.Descendants(ui + "DataTemplate"), template => (string?)template.Attribute(X + "Key") == "HistoryRowTemplate");
        var xaml = host.ToString();
        foreach (var space in new[] { "ViewModels", "Views" })
        {
            xaml = xaml.Replace($"clr-namespace:DSOptimizer.App.{space}\"", $"clr-namespace:DSOptimizer.App.{space};assembly=DSOptimizer\"");
        }

        var grid = (Grid)XamlReader.Parse(xaml);
        var list = grid.Children.OfType<ListBox>().Single();
        list.ItemsSource = new[] { row };
        for (var i = 0; i < 2; i++)
        {
            grid.Measure(new Size(width, 300));
            grid.Arrange(new Rect(0, 0, width, 300));
            grid.UpdateLayout();
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);
        }

        return list;
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
        => Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(root)).Select(i => VisualTreeHelper.GetChild(root, i))
            .SelectMany(child => new[] { child }.Concat(Descendants(child)));
}
