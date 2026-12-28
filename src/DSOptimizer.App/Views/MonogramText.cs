using System;
using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace DSOptimizer.App.Views;

/// <summary>
/// Litera zamiast ikony programu, wyśrodkowana według swojego kształtu (nie według wysokości wiersza czcionki). Zwykły
/// <see cref="System.Windows.Controls.TextBlock"/> w szablonie trafiłby do drzewa czytnika ekranu; ten element nie ma peera, bo nazwę
/// programu mówi już wiersz.
/// </summary>
public sealed class MonogramText : FrameworkElement
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(MonogramText),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
        typeof(MonogramText), new FrameworkPropertyMetadata(SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(typeof(MonogramText));

    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(MonogramText));

    public static readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(typeof(MonogramText));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public FontWeight FontWeight
    {
        get => (FontWeight)GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (drawingContext is null)
        {
            throw new ArgumentNullException(nameof(drawingContext));
        }

        if (string.IsNullOrEmpty(Text))
        {
            return;
        }

        var scale = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var text = new FormattedText(
            Text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(FontFamily, FontStyles.Normal, FontWeight, FontStretches.Normal),
            FontSize, Foreground, null, TextOptions.GetTextFormattingMode(this), scale);
        var shape = text.BuildGeometry(default).Bounds;
        if (shape.IsEmpty)
        {
            return;
        }

        // Początek na całym pikselu, żeby litera nie była rozmyta.
        double Snap(double value) => Math.Round(value * scale, MidpointRounding.AwayFromZero) / scale;
        drawingContext.DrawText(text, new Point(
            Snap(((ActualWidth - shape.Width) / 2) - shape.X),
            Snap(((ActualHeight - shape.Height) / 2) - shape.Y)));
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        InvalidateVisual();
    }
}
