using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ReClassNET.Extensions;
using ReClassNET.Forms;
using ReClassNET.Memory;
using ReClassNET.Nodes;
using ReClassNET.UI;

namespace ReClassNET.Controls;

public class MemoryViewControl : Control
{
    public sealed record SelectedNodeInfo(BaseNode Node, RemoteProcess Process, MemoryBuffer Memory, IntPtr Address, int Level);
    private readonly List<SelectedNodeInfo> selected = new();
    private readonly List<HotSpot> spots = new();
    private readonly IconProvider icons = new();
    private readonly MemoryBuffer memory = new();
    private ClassNode node;
    private Size extent;
    private IntPtr? previewAddress;
    private MemoryPreview preview;
    public event Action<HotSpot> ChangeType;
    public ClassNode Node
    {
        get => node;
        set { ClearSelection(); spots.Clear(); previewAddress = null; preview = null; ToolTip.SetTip(this,null); node = value; extent = default; InvalidateMeasure(); InvalidateVisual(); }
    }

    public MemoryViewControl() { Focusable = true; ClipToBounds = true; }
    protected override Size MeasureOverride(Size availableSize) => extent;

    public override void Render(DrawingContext graphics)
    {
        base.Render(graphics);
        graphics.FillRectangle(Program.Settings.BackgroundColor.ToBrush(), new Rect(Bounds.Size));
        spots.Clear();
        if (node == null) return;
        var process = Program.RemoteProcess;
        IntPtr address;
        try { address = process.ParseAddress(node.AddressFormula); }
        catch (AddressParser.ParseException) { address = IntPtr.Zero; }
        memory.Size = node.MemorySize;
        memory.UpdateFrom(process, address);
        var scroll = this.FindAncestorOfType<ScrollViewer>();
        var top = (int)(scroll?.Offset.Y ?? 0);
        var visibleHeight = (int)(scroll?.Viewport.Height ?? Bounds.Height);
        var context = new DrawContext
        {
            Settings = Program.Settings, Graphics = graphics, Font = Program.MonoSpaceFont,
            IconProvider = icons, Process = process, Memory = memory, Address = address,
            CurrentTime = DateTime.UtcNow, HotSpots = spots,
            ClientArea = new System.Drawing.Rectangle(0, top, (int)Math.Max(Bounds.Width, 32), Math.Max(32,visibleHeight)),
            MultipleNodesSelected = selected.Count > 1
        };
        if (preview != null && ToolTip.GetIsOpen(this)) preview.InvalidateVisual();
        var drawn = node.Draw(context, 0, 0);
        var size = new Size(drawn.Width + 12, drawn.Height + 8);
        if (size != extent)
        {
            extent = size;
            Dispatcher.UIThread.Post(InvalidateMeasure);
        }
    }

    public IReadOnlyList<SelectedNodeInfo> GetSelectedNodes() => selected.ToList();
    public void ClearSelection() => SetSelectedNodes(Array.Empty<SelectedNodeInfo>());
    public void SetSelectedNodes(IEnumerable<SelectedNodeInfo> nodes)
    {
        foreach (var item in selected) item.Node.IsSelected = false;
        selected.Clear();
        selected.AddRange(nodes);
        foreach (var item in selected) item.Node.IsSelected = true;
        InvalidateVisual();
    }

    protected override async void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        var p = e.GetPosition(this);
        var hits = spots.Where(h => h.Rect.Contains((int)p.X, (int)p.Y)).ToArray();
        var row = hits.LastOrDefault(h => h.Type == HotSpotType.Select);
        var right = e.GetCurrentPoint(this).Properties.IsRightButtonPressed;
        if (row != null && (!right || !row.Node.IsSelected))
        {
            var item = new SelectedNodeInfo(row.Node, row.Process, row.Memory, row.Address, row.Level);
            if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
                SetSelectedNodes(selected.Contains(item) ? selected.Where(i => i != item).ToArray() : selected.Append(item).ToArray());
            else if (e.KeyModifiers.HasFlag(KeyModifiers.Shift) && selected.Count > 0)
            {
                var rows = spots.Where(s => s.Type == HotSpotType.Select).ToList();
                var a = rows.FindIndex(s => s.Node == selected[0].Node);
                var b = rows.IndexOf(row);
                if (a >= 0) SetSelectedNodes(rows.Skip(Math.Min(a,b)).Take(Math.Abs(a-b)+1).Select(s => new SelectedNodeInfo(s.Node,s.Process,s.Memory,s.Address,s.Level)));
            }
            else SetSelectedNodes(new[] { item });
        }
        if (right) return;
        var hit = hits.LastOrDefault(h => h.Type != HotSpotType.Select && (h.Type != HotSpotType.Edit || e.ClickCount == 2));
        if (hit == null) { if (e.ClickCount == 2 && row != null) row.Node.ToggleLevelOpen(row.Level); }
        else if (hit.Type == HotSpotType.OpenClose) hit.Node.ToggleLevelOpen(hit.Level);
        else if (hit.Type == HotSpotType.Click || hit.Type == HotSpotType.DoubleClick && e.ClickCount == 2) hit.Node.Update(hit);
        else if (hit.Type == HotSpotType.Edit && hit.Id != HotSpot.ReadOnlyId) await Edit(hit);
        else if (hit.Type == HotSpotType.Context) ContextMenu?.Open(this);
        else if (hit.Type == HotSpotType.Delete) { hit.Node.GetParentContainer()?.RemoveNode(hit.Node); ClearSelection(); }
        else if (hit.Type is HotSpotType.ChangeClassType or HotSpotType.ChangeEnumType or HotSpotType.ChangeWrappedType) ChangeType?.Invoke(hit);
        InvalidateVisual();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key is not (Key.Up or Key.Down)) return;
        var rows = spots.Where(h => h.Type == HotSpotType.Select).ToList();
        if (rows.Count == 0) return;
        var index = rows.FindIndex(h => h.Node == selected.LastOrDefault()?.Node);
        var row = rows[Math.Clamp(index + (e.Key == Key.Up ? -1 : 1), 0, rows.Count - 1)];
        var item = new SelectedNodeInfo(row.Node,row.Process,row.Memory,row.Address,row.Level);
        SetSelectedNodes(e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? selected.Append(item).Distinct().ToArray() : new[] { item });
        this.BringIntoView(new Rect(row.Rect.X,row.Rect.Y,16,row.Rect.Height));
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var p = e.GetPosition(this);
        var hit = spots.LastOrDefault(h => h.Type == HotSpotType.Select && h.Rect.Contains((int)p.X, (int)p.Y));
        if (selected.Count < 2 && hit != null && hit.Node.UseMemoryPreviewToolTip(hit,out var address))
        {
            if (previewAddress != address)
            {
                preview = new MemoryPreview(hit.Process,address,icons);
                ToolTip.SetTip(this,preview);
                previewAddress = address;
            }
        }
        else
        {
            previewAddress = null;
            preview = null;
            ToolTip.SetTip(this, selected.Count > 1 ? UiText.Format("{0} nodes, {1} bytes", selected.Count, selected.Sum(n => n.Node.MemorySize)) : hit?.Node.GetToolTipText(hit));
        }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        if (preview != null && ToolTip.GetIsOpen(this))
        {
            preview.Resize(Math.Sign(e.Delta.Y));
            e.Handled = true;
        }
        else base.OnPointerWheelChanged(e);
    }

    public async void ShowNodeNameEditBox(BaseNode target)
    {
        var hit = spots.FirstOrDefault(h => h.Node == target && h.Type == HotSpotType.Edit && h.Id == HotSpot.NameId);
        if (hit != null) await Edit(hit);
    }

    private async Task Edit(HotSpot hit)
    {
        var value = await Dialogs.Prompt((Window)TopLevel.GetTopLevel(this), UiText.Format("Edit {0}", hit.Node.Name), hit.Text);
        if (value == null) return;
        hit.Text = value;
        try { hit.Node.Update(hit); }
        catch (Exception ex) { Program.Logger.Log(ex); }
        InvalidateVisual();
    }
}
