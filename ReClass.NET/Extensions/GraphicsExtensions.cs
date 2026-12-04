using System.Collections.Concurrent;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using DrawingColor = System.Drawing.Color;

namespace ReClassNET.Extensions;

public static class GraphicsExtensions
{
    private static readonly ConcurrentDictionary<int, IBrush> brushCache = new();

    public static IBrush ToBrush(this DrawingColor color) =>
        brushCache.GetOrAdd(color.ToArgb(), static argb =>
        {
            var c = DrawingColor.FromArgb(argb);
            return new ImmutableSolidColorBrush(Color.FromArgb(c.A, c.R, c.G, c.B));
        });

    internal static FormattedText FormatText(string text, Typeface typeface, DrawingColor color) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, typeface, 13, color.ToBrush());

    public static void DrawStringEx(this DrawingContext context, string text, Typeface typeface, DrawingColor color, int x, int y)
    {
        var run = FormatText(text, typeface, color);
        context.DrawText(run, new Point(x, y));
    }

    public static void FillRectangle(this DrawingContext context, DrawingColor color, int x, int y, int width, int height) =>
        context.FillRectangle(color.ToBrush(), new Rect(x, y, width, height));
}
