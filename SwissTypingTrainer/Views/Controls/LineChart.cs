using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SwissTypingTrainer.Views.Controls;

/// <summary>
/// A small line chart drawn by hand (no chart library needed): one series,
/// a few grid lines, the latest value marked, and a readout under the mouse.
/// </summary>
public sealed class LineChart : FrameworkElement
{
    // TopMargin leaves room for the readout text above the plot, so it never covers the line.
    private const double LeftMargin = 40, RightMargin = 14, TopMargin = 26, BottomMargin = 10;
    private int _hoverIndex = -1;

    public static readonly DependencyProperty ValuesProperty = DependencyProperty.Register(
        nameof(Values), typeof(IReadOnlyList<double>), typeof(LineChart),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty LineBrushProperty = DependencyProperty.Register(
        nameof(LineBrush), typeof(Brush), typeof(LineChart),
        new FrameworkPropertyMetadata(Brushes.DodgerBlue, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty UnitProperty = DependencyProperty.Register(
        nameof(Unit), typeof(string), typeof(LineChart),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MaxYProperty = DependencyProperty.Register(
        nameof(MaxY), typeof(double), typeof(LineChart),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The data points, oldest first.</summary>
    public IReadOnlyList<double>? Values
    {
        get => (IReadOnlyList<double>?)GetValue(ValuesProperty);
        set => SetValue(ValuesProperty, value);
    }

    public Brush LineBrush
    {
        get => (Brush)GetValue(LineBrushProperty);
        set => SetValue(LineBrushProperty, value);
    }

    /// <summary>Shown after numbers, e.g. "WPM" or "%".</summary>
    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    /// <summary>Optional upper limit of the Y axis (100 for accuracy).</summary>
    public double MaxY
    {
        get => (double)GetValue(MaxYProperty);
        set => SetValue(MaxYProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        // A transparent background makes the whole area react to the mouse.
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));

        var muted = Resource("MutedTextBrush", Brushes.Gray);
        var grid = Resource("BorderBrush", Brushes.DimGray);
        var text = Resource("TextBrush", Brushes.White);
        var surface = Resource("SurfaceBrush", Brushes.Black);

        var values = Values;
        if (values is null || values.Count == 0)
        {
            var empty = Text("Noch keine Daten", muted, 13);
            dc.DrawText(empty, new Point((ActualWidth - empty.Width) / 2, (ActualHeight - empty.Height) / 2));
            return;
        }

        // Y range with a little room above and below
        double min = values.Min(), max = values.Max();
        double low = Math.Floor(Math.Max(0, min - (max - min) * 0.15 - 1));
        double high = Math.Ceiling(max + (max - min) * 0.15 + 1);
        if (!double.IsNaN(MaxY)) high = Math.Min(high, MaxY);
        if (high <= low) high = low + 1;

        var plot = new Rect(LeftMargin, TopMargin,
            Math.Max(1, ActualWidth - LeftMargin - RightMargin),
            Math.Max(1, ActualHeight - TopMargin - BottomMargin));

        Point ToPoint(int i, double v) => new(
            plot.Left + (values.Count == 1 ? plot.Width / 2 : plot.Width * i / (values.Count - 1)),
            plot.Bottom - plot.Height * (v - low) / (high - low));

        // Recessive grid: 3 lines with labels
        var gridPen = new Pen(grid, 1);
        foreach (double v in new[] { low, (low + high) / 2, high })
        {
            double y = plot.Bottom - plot.Height * (v - low) / (high - low);
            dc.DrawLine(gridPen, new Point(plot.Left, y), new Point(plot.Right, y));
            var label = Text($"{v:0}", muted, 11);
            dc.DrawText(label, new Point(plot.Left - label.Width - 8, y - label.Height / 2));
        }

        // The line itself (2 px, rounded)
        var linePen = new Pen(LineBrush, 2) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(ToPoint(0, values[0]), false, false);
            for (int i = 1; i < values.Count; i++)
                ctx.LineTo(ToPoint(i, values[i]), true, true);
        }
        geometry.Freeze();
        dc.DrawGeometry(null, linePen, geometry);

        // Marker on the latest value (or the hovered one), with a ring in the surface color
        int marked = _hoverIndex >= 0 && _hoverIndex < values.Count ? _hoverIndex : values.Count - 1;
        var markerPoint = ToPoint(marked, values[marked]);
        if (_hoverIndex >= 0)
            dc.DrawLine(new Pen(grid, 1), new Point(markerPoint.X, plot.Top), new Point(markerPoint.X, plot.Bottom));
        dc.DrawEllipse(LineBrush, new Pen(surface, 2), markerPoint, 5, 5);

        // Readout above the plot: latest value, or the one under the mouse ("Übung 12: 23 WPM")
        string prefix = _hoverIndex >= 0 ? $"Übung {marked + 1}" : $"Letzte Übung ({marked + 1})";
        var readout = Text($"{prefix}: {values[marked]:0.#} {Unit}", text, 12);
        dc.DrawText(readout, new Point(plot.Right - readout.Width, 2));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var values = Values;
        if (values is null || values.Count == 0) return;
        double plotWidth = Math.Max(1, ActualWidth - LeftMargin - RightMargin);
        double relative = (e.GetPosition(this).X - LeftMargin) / plotWidth;
        int index = (int)Math.Round(Math.Clamp(relative, 0, 1) * (values.Count - 1));
        if (index != _hoverIndex)
        {
            _hoverIndex = index;
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        _hoverIndex = -1;
        InvalidateVisual();
    }

    private FormattedText Text(string s, Brush brush, double size) =>
        new(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface("Segoe UI"), size, brush,
            VisualTreeHelper.GetDpi(this).PixelsPerDip);

    private Brush Resource(string key, Brush fallback) => TryFindResource(key) as Brush ?? fallback;
}
