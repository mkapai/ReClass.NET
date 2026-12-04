using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Media;
using ReClassNET.Extensions;
using ReClassNET.Memory;
using ReClassNET.Nodes;
using ReClassNET.UI;

namespace ReClassNET.Controls;

internal sealed class MemoryPreview : Control
{
    private readonly DrawContext context;
    private readonly List<BaseHexNode> nodes = new();

    internal MemoryPreview(RemoteProcess process, IntPtr address, IconProvider icons)
    {
        context = new DrawContext
        {
            Process = process, Address = address, Settings = Program.Settings, Font = Program.MonoSpaceFont,
            IconProvider = icons, Memory = new MemoryBuffer(), HotSpots = new List<HotSpot>()
        };
        Width = 900;
        SetRowCount(10);
    }

    internal void Resize(int delta) => SetRowCount(Math.Max(10, nodes.Count + delta));
    private void SetRowCount(int count)
    {
        while (nodes.Count < count)
        {
            BaseHexNode node = IntPtr.Size == 8 ? new Hex64Node() : new Hex32Node();
            node.Offset = nodes.Count * IntPtr.Size;
            nodes.Add(node);
        }
        if (count < nodes.Count) nodes.RemoveRange(count, nodes.Count - count);
        context.Memory.Size = count * IntPtr.Size;
        Height = count * context.Font.Height;
        InvalidateVisual();
    }

    public override void Render(DrawingContext graphics)
    {
        var rect = new Avalonia.Rect(Bounds.Size);
        graphics.FillRectangle(context.Settings.BackgroundColor.ToBrush(), rect);
        context.Graphics = graphics;
        context.ClientArea = new System.Drawing.Rectangle(0,0,(int)Bounds.Width,(int)Bounds.Height);
        context.CurrentTime = DateTime.UtcNow;
        context.HotSpots.Clear();
        context.Memory.UpdateFrom(context.Process,context.Address);
        for (var i = 0; i < nodes.Count; ++i) nodes[i].Draw(context,0,i * context.Font.Height);
        graphics.DrawRectangle(new Pen(context.Settings.TypeColor.ToBrush(), 1), rect.Deflate(0.5));
    }
}
