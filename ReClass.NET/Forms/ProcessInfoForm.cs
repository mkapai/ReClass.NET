using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using ReClassNET.Memory;
using ReClassNET.UI;

namespace ReClassNET.Forms;

public sealed class ProcessInfoForm : Window
{
    public ProcessInfoForm(RemoteProcess process)
    {
        this[!Window.TitleProperty] = UiText.Bind("Modules and sections");
        UiTheme.StyleWindow(this);
        Width = 980;
        Height = 620;
        MinWidth = 680;
        MinHeight = 420;

        var mono = UiTheme.GetMonoFontFamily();
        var filter = new TextBox { [!TextBox.WatermarkProperty] = UiText.Bind("Filter modules or sections…") };

        var modules = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<Module>((m, _) =>
            {
                if (m == null) return null;
                var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("140,140,100,170,*") };
                var s = new TextBlock { Text = m.Start.ToString(Constants.AddressHexFormat), FontFamily = mono };
                UiTheme.BindResource(s, TextBlock.ForegroundProperty, "AppSuccessBrush");
                var e = new TextBlock { Text = m.End.ToString(Constants.AddressHexFormat), FontFamily = mono };
                e.Classes.Add("muted");
                var sz = new TextBlock { Text = $"0x{m.Size.ToInt64():X}", FontFamily = mono };
                var n = new TextBlock { Text = m.Name, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
                var p = new TextBlock { Text = m.Path, TextTrimming = TextTrimming.CharacterEllipsis };
                p.Classes.Add("muted");
                Grid.SetColumn(s, 0); Grid.SetColumn(e, 1); Grid.SetColumn(sz, 2); Grid.SetColumn(n, 3); Grid.SetColumn(p, 4);
                grid.Children.Add(s); grid.Children.Add(e); grid.Children.Add(sz); grid.Children.Add(n); grid.Children.Add(p);
                return grid;
            })
        };

        var sections = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<Section>((sec, _) =>
            {
                if (sec == null) return null;
                var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("140,140,100,110,110,90,*") };
                var s = new TextBlock { Text = sec.Start.ToString(Constants.AddressHexFormat), FontFamily = mono };
                UiTheme.BindResource(s, TextBlock.ForegroundProperty, "AppSuccessBrush");
                var e = new TextBlock { Text = sec.End.ToString(Constants.AddressHexFormat), FontFamily = mono };
                e.Classes.Add("muted");
                var sz = new TextBlock { Text = $"0x{sec.Size.ToInt64():X}", FontFamily = mono };
                var n = new TextBlock { Text = sec.Name, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
                var prot = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(sec.Protection.ToString()) };
                var cat = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(sec.Category.ToString()) };
                var mod = new TextBlock { Text = sec.ModuleName, TextTrimming = TextTrimming.CharacterEllipsis };
                mod.Classes.Add("muted");
                Grid.SetColumn(s, 0); Grid.SetColumn(e, 1); Grid.SetColumn(sz, 2); Grid.SetColumn(n, 3);
                Grid.SetColumn(prot, 4); Grid.SetColumn(cat, 5); Grid.SetColumn(mod, 6);
                grid.Children.Add(s); grid.Children.Add(e); grid.Children.Add(sz); grid.Children.Add(n);
                grid.Children.Add(prot); grid.Children.Add(cat); grid.Children.Add(mod);
                return grid;
            })
        };

        Border WrapWithHeader(ListBox list, string cols, params (string Key, int Col)[] headers)
        {
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions(cols) };
            foreach (var (key, col) in headers)
            {
                var tb = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(key), FontWeight = FontWeight.SemiBold, FontSize = 12 };
                tb.Classes.Add("muted");
                Grid.SetColumn(tb, col);
                grid.Children.Add(tb);
            }
            var dock = new DockPanel();
            var h = new Border { Classes = { "table-header" }, Child = grid };
            DockPanel.SetDock(h, Dock.Top);
            dock.Children.Add(h);
            dock.Children.Add(list);
            return new Border { Child = dock };
        }

        var tabs = new TabControl
        {
            Items =
            {
                new TabItem
                {
                    [!TabItem.HeaderProperty] = UiText.Bind("Modules"),
                    Content = WrapWithHeader(modules, "140,140,100,170,*", ("Start", 0), ("End", 1), ("Size", 2), ("Name", 3), ("Path", 4))
                },
                new TabItem
                {
                    [!TabItem.HeaderProperty] = UiText.Bind("Sections"),
                    Content = WrapWithHeader(sections, "140,140,100,110,110,90,*", ("Start", 0), ("End", 1), ("Size", 2), ("Name", 3), ("Protection", 4), ("Category", 5), ("Module", 6))
                }
            }
        };
        var tabBorder = new Border
        {
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            Child = tabs
        };
        UiTheme.BindResource(tabBorder, Border.BorderBrushProperty, "AppBorderBrush");

        List<Module> allModules = new();
        List<Section> allSections = new();

        void ApplyFilter()
        {
            var q = filter.Text ?? string.Empty;
            modules.ItemsSource = string.IsNullOrWhiteSpace(q)
                ? allModules
                : allModules.Where(m => $"{m.Name} {m.Path} {m.Start:X}".Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
            sections.ItemsSource = string.IsNullOrWhiteSpace(q)
                ? allSections
                : allSections.Where(s => $"{s.Name} {s.ModuleName} {s.Start:X}".Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        IntPtr? Address() => tabs.SelectedIndex == 0 ? (modules.SelectedItem as Module)?.Start : (sections.SelectedItem as Section)?.Start;
        void NewClass() { if (Address() is { } a) LinkedWindowFeatures.CreateClassAtAddress(a, true); }
        void Refresh()
        {
            process.UpdateProcessInformations();
            allModules = process.Modules.ToList();
            allSections = process.Sections.ToList();
            ApplyFilter();
        }

        filter.TextChanged += (_, _) => ApplyFilter();
        modules.DoubleTapped += (_, _) => NewClass();
        sections.DoubleTapped += (_, _) => NewClass();

        var bottom = new DockPanel();
        var close = Dialogs.Button("Close", Close);
        close.IsCancel = true;
        var right = Dialogs.RightRow(
            Dialogs.Button("Set class address", () => { if (Address() is { } a) LinkedWindowFeatures.SetCurrentClassAddress(a); }),
            Dialogs.PrimaryButton("Create class", NewClass),
            close);
        DockPanel.SetDock(right, Dock.Right);
        bottom.Children.Add(right);
        bottom.Children.Add(Dialogs.Row(
            Dialogs.Button("Refresh", Refresh),
            Dialogs.Button("Dump…", async () =>
            {
                var item = tabs.SelectedIndex == 0 ? modules.SelectedItem : sections.SelectedItem;
                if (item == null) return;
                try
                {
                    if (await Dialogs.Save(this, "Dump memory", ".bin") is not { } path) return;
                    using var file = File.Create(path);
                    if (item is Module m) Dumper.DumpModule(process, m, file);
                    else Dumper.DumpSection(process, (Section)item, file);
                }
                catch (Exception ex) { Program.Logger.Log(ex); }
            })));

        Content = Dialogs.Panel(tabBorder, filter, bottom);
        Opened += (_, _) => Refresh();
    }
}
