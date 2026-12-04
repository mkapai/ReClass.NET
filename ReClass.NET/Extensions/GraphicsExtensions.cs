using System.Globalization;
using Avalonia;
using Avalonia.Media;
using DrawingColor = System.Drawing.Color;

namespace ReClassNET.Extensions;

public static class GraphicsExtensions
{
    public static SolidColorBrush ToBrush(this DrawingColor color) =>
        new(Color.FromArgb(color.A, color.R, color.G, color.B));

    public static void DrawStringEx(this DrawingContext context, string text, Typeface typeface, DrawingColor color, int x, int y)
    {
        var run = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 13, color.ToBrush());
        context.DrawText(run, new Point(x, y));
    }

    public static void FillRectangle(this DrawingContext context, DrawingColor color, int x, int y, int width, int height) =>
        context.FillRectangle(color.ToBrush(), new Rect(x, y, width, height));
}
