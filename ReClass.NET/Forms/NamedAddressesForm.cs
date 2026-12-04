using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using ReClassNET.Memory;
using ReClassNET.UI;

namespace ReClassNET.Forms;

public sealed class NamedAddressesForm : Window
{
    public NamedAddressesForm(RemoteProcess process)
    {
        this[!Window.TitleProperty] = UiText.Bind("Named addresses");
        UiTheme.StyleWindow(this);
        Width = 640;
        Height = 460;
        MinWidth = 480;
        MinHeight = 320;

        var mono = UiTheme.GetMonoFontFamily();
        var list = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<KeyValuePair<IntPtr, string>>((p, _) =>
            {
                var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("180,*") };
                var addr = new TextBlock { Text = p.Key.ToString(Constants.AddressHexFormat), FontFamily = mono };
                UiTheme.BindResource(addr, TextBlock.ForegroundProperty, "AppSuccessBrush");
                var lbl = new TextBlock { Text = p.Value, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
                Grid.SetColumn(addr, 0); Grid.SetColumn(lbl, 1);
                grid.Children.Add(addr); grid.Children.Add(lbl);
                return grid;
            })
        };

        var headerGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("180,*") };
        var hAddr = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Address"), FontWeight = FontWeight.SemiBold, FontSize = 12 };
        hAddr.Classes.Add("muted");
        var hName = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Name"), FontWeight = FontWeight.SemiBold, FontSize = 12 };
        hName.Classes.Add("muted");
        Grid.SetColumn(hAddr, 0); Grid.SetColumn(hName, 1);
        headerGrid.Children.Add(hAddr); headerGrid.Children.Add(hName);
        var header = new Border { Classes = { "table-header" }, Child = headerGrid };

        var dock = new DockPanel();
        DockPanel.SetDock(header, Dock.Top);
        dock.Children.Add(header);
        dock.Children.Add(list);
        var border = new Border
        {
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            ClipToBounds = true,
            Child = dock
        };
        UiTheme.BindResource(border, Border.BorderBrushProperty, "AppBorderBrush");

        var address = new TextBox { [!TextBox.WatermarkProperty] = UiText.Bind("Address"), Width = 175, FontFamily = mono };
        var name = new TextBox { [!TextBox.WatermarkProperty] = UiText.Bind("Name"), Width = 185 };

        void Refresh() => list.ItemsSource = process.NamedAddresses.OrderBy(p => p.Key).ToList();
        void AddEntry()
        {
            if (string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(address.Text)) return;
            try
            {
                process.NamedAddresses[process.ParseAddress(address.Text)] = name.Text.Trim();
                address.Text = string.Empty;
                name.Text = string.Empty;
                Refresh();
            }
            catch (Exception ex) { Program.Logger.Log(ex); }
        }

        name.KeyDown += (_, e) => { if (e.Key == Key.Enter) { AddEntry(); e.Handled = true; } };

        var close = Dialogs.Button("Close", Close);
        close.IsCancel = true;

        var bottom = new DockPanel();
        var right = Dialogs.RightRow(
            Dialogs.Button("Remove", () => { if (list.SelectedItem is KeyValuePair<IntPtr, string> p) { process.NamedAddresses.Remove(p.Key); Refresh(); } }),
            close);
        DockPanel.SetDock(right, Dock.Right);
        bottom.Children.Add(right);
        bottom.Children.Add(Dialogs.Row(address, name, Dialogs.PrimaryButton("Add", AddEntry)));

        Content = Dialogs.Panel(border, bottom: bottom);
        Refresh();
    }
}
