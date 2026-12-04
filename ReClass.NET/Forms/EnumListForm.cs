using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using ReClassNET.Project;
using ReClassNET.UI;

namespace ReClassNET.Forms;

public sealed class EnumListForm : Window
{
    public EnumListForm(ReClassNetProject project)
    {
        this[!Window.TitleProperty] = UiText.Bind("Enumerations");
        UiTheme.StyleWindow(this);
        Width = 600;
        Height = 450;
        MinWidth = 460;
        MinHeight = 320;

        var mono = UiTheme.GetMonoFontFamily();
        var list = new ListBox
        {
            ItemTemplate = new FuncDataTemplate<EnumDescription>((e, _) =>
            {
                if (e == null) return null;
                var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,110,80,70") };
                var name = new TextBlock { Text = e.Name, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
                var size = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(e.Size.ToString()) };
                size.Classes.Add("muted");
                var flags = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(e.UseFlagsMode ? "Yes" : "No") };
                flags.Classes.Add("muted");
                var count = new TextBlock { Text = e.Values.Count.ToString(), FontFamily = mono };
                Grid.SetColumn(name, 0); Grid.SetColumn(size, 1); Grid.SetColumn(flags, 2); Grid.SetColumn(count, 3);
                grid.Children.Add(name); grid.Children.Add(size); grid.Children.Add(flags); grid.Children.Add(count);
                return grid;
            })
        };

        var headerGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,110,80,70") };
        void AddHeader(int col, string key)
        {
            var tb = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(key), FontWeight = FontWeight.SemiBold, FontSize = 12 };
            tb.Classes.Add("muted");
            Grid.SetColumn(tb, col);
            headerGrid.Children.Add(tb);
        }
        AddHeader(0, "Name");
        AddHeader(1, "Size");
        AddHeader(2, "Flags");
        AddHeader(3, "Count");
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

        void Refresh() => list.ItemsSource = project.Enums.ToList();
        async void Edit(bool create)
        {
            try
            {
                var item = create ? EnumDescription.Default : list.SelectedItem as EnumDescription;
                if (item == null) return;
                if (await new EnumEditorForm(item).ShowDialog<bool>(this) && create) project.AddEnum(item);
                Refresh();
            }
            catch (Exception ex) { Program.Logger.Log(ex); }
        }

        list.DoubleTapped += (_, _) => Edit(false);
        var close = Dialogs.Button("Close", Close);
        close.IsCancel = true;

        var bottom = new DockPanel();
        var right = Dialogs.RightRow(close);
        DockPanel.SetDock(right, Dock.Right);
        bottom.Children.Add(right);
        bottom.Children.Add(Dialogs.Row(
            Dialogs.PrimaryButton("New", () => Edit(true)),
            Dialogs.Button("Edit", () => Edit(false)),
            Dialogs.Button("Remove", () =>
            {
                try { if (list.SelectedItem is EnumDescription e) project.RemoveEnum(e); Refresh(); }
                catch (Exception ex) { Program.Logger.Log(ex); }
            })));

        Content = Dialogs.Panel(border, bottom: bottom);
        Refresh();
    }
}
