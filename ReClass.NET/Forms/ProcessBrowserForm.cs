using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using ReClassNET.Memory;
using ReClassNET.UI;

namespace ReClassNET.Forms;

public sealed class ProcessBrowserForm : Window
{
    private readonly CheckBox symbols = new() { [!ContentControl.ContentProperty] = UiText.Bind("Load symbols"), IsVisible = OperatingSystem.IsWindows() };
    public bool LoadSymbols => symbols.IsChecked == true;

    public ProcessBrowserForm(string previous)
    {
        this[!Window.TitleProperty] = UiText.Bind("Attach to process");
        UiTheme.StyleWindow(this);
        Width = 840;
        Height = 560;
        MinWidth = 600;
        MinHeight = 400;

        var mono = UiTheme.GetMonoFontFamily();
        var filter = new TextBox { [!TextBox.WatermarkProperty] = UiText.Bind("Filter by name, PID or path") };
        var countText = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        countText.Classes.Add("muted");

        var list = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<ProcessInfo>((p, _) =>
            {
                if (p is null) return null;
                var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("26,82,210,*") };
                var img = new Image { Width = 16, Height = 16, Source = p.Icon, VerticalAlignment = VerticalAlignment.Center };
                var pid = new TextBlock { Text = p.Id.ToString(), FontFamily = mono, VerticalAlignment = VerticalAlignment.Center };
                pid.Classes.Add("muted");
                var name = new TextBlock { Text = p.Name, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                var path = new TextBlock { Text = p.Path, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                path.Classes.Add("muted");

                Grid.SetColumn(img, 0);
                Grid.SetColumn(pid, 1);
                Grid.SetColumn(name, 2);
                Grid.SetColumn(path, 3);
                grid.Children.Add(img);
                grid.Children.Add(pid);
                grid.Children.Add(name);
                grid.Children.Add(path);
                return grid;
            })
        };

        var headerGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("26,82,210,*") };
        void AddHeader(int col, string key)
        {
            var tb = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(key), FontWeight = FontWeight.SemiBold, FontSize = 12 };
            tb.Classes.Add("muted");
            Grid.SetColumn(tb, col);
            headerGrid.Children.Add(tb);
        }
        AddHeader(1, "PID");
        AddHeader(2, "Process");
        AddHeader(3, "Path");
        var header = new Border { Classes = { "table-header" }, Child = headerGrid };

        var listDock = new DockPanel();
        DockPanel.SetDock(header, Dock.Top);
        listDock.Children.Add(header);
        listDock.Children.Add(list);
        var listBorder = new Border
        {
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            ClipToBounds = true,
            Child = listDock
        };
        UiTheme.BindResource(listBorder, Border.BorderBrushProperty, "AppBorderBrush");

        var hide = new CheckBox { [!ContentControl.ContentProperty] = UiText.Bind("Hide common processes") };
        var processes = Program.CoreFunctions.EnumerateProcesses().OrderBy(p => p.Name).ToList();
        var common = new[] { "system", "svchost.exe", "services.exe", "wininit.exe", "csrss.exe", "lsass.exe", "winlogon.exe", "dwm.exe" };

        void Filter()
        {
            var items = processes.Where(p =>
                (hide.IsChecked != true || !common.Contains(p.Name, StringComparer.OrdinalIgnoreCase)) &&
                $"{p.Id} {p.Name} {p.Path}".Contains(filter.Text ?? "", StringComparison.OrdinalIgnoreCase)).ToList();
            list.ItemsSource = items;
            countText[!TextBlock.TextProperty] = UiText.Bind("{0} processes", items.Count);
        }

        void Accept() { if (list.SelectedItem is ProcessInfo p) Close(p); }

        Filter();
        list.SelectedItem = processes.FirstOrDefault(p => p.Name == previous);
        filter.TextChanged += (_, _) => Filter();
        hide.IsCheckedChanged += (_, _) => Filter();
        list.DoubleTapped += (_, _) => Accept();

        var attach = Dialogs.PrimaryButton("Attach", Accept);
        attach.IsDefault = true;
        var cancel = Dialogs.Button("Cancel", Close);
        cancel.IsCancel = true;

        var bottom = new DockPanel();
        var right = Dialogs.RightRow(attach, cancel);
        DockPanel.SetDock(right, Dock.Right);
        bottom.Children.Add(right);
        bottom.Children.Add(Dialogs.Row(
            Dialogs.Button("Refresh", () => { processes = Program.CoreFunctions.EnumerateProcesses().OrderBy(p => p.Name).ToList(); Filter(); }),
            hide, symbols, countText));

        Content = Dialogs.Panel(listBorder, filter, bottom);
        Opened += (_, _) => filter.Focus();
    }
}
