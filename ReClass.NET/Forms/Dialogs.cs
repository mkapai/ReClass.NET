using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using ReClassNET.UI;

namespace ReClassNET.Forms;

internal static class Dialogs
{
    internal static Window Window(string title, double width, double height, Control content)
    {
        var window = new Window
        {
            [!Avalonia.Controls.Window.TitleProperty] = UiText.Bind(title),
            Width = width,
            Height = height,
            Content = content,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        UiTheme.StyleWindow(window);
        return window;
    }

    private static readonly Lazy<WindowIcon> icon = new(() =>
    {
        using var stream = AssetLoader.Open(new Uri("avares://ReClass.NET/Resources/Icon/ReClassNet.ico"));
        return new WindowIcon(stream);
    });
    internal static WindowIcon AppIcon => icon.Value;

    internal static readonly Avalonia.Controls.Templates.FuncDataTemplate<Enum> EnumTemplate = new((value, _) =>
        value == null ? null : new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(value.ToString()) });

    internal static Button Button(string title, Action clicked)
    {
        var button = new Button { [!ContentControl.ContentProperty] = UiText.Bind(title) };
        button.Click += (_, _) => clicked();
        return button;
    }

    internal static Button PrimaryButton(string title, Action clicked)
    {
        var button = Button(title, clicked);
        button.Classes.Add("accent");
        return button;
    }

    internal static StackPanel Row(params Control[] children)
    {
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center
        };
        foreach (var child in children) row.Children.Add(child);
        return row;
    }

    internal static StackPanel RightRow(params Control[] children)
    {
        var row = Row(children);
        row.HorizontalAlignment = HorizontalAlignment.Right;
        return row;
    }

    internal static DockPanel Panel(Control body, Control top = null, Control bottom = null)
    {
        var panel = new DockPanel { Margin = new Thickness(14) };
        if (top != null)
        {
            top.Margin = new Thickness(top.Margin.Left, top.Margin.Top, top.Margin.Right, top.Margin.Bottom + 10);
            DockPanel.SetDock(top, Dock.Top);
            panel.Children.Add(top);
        }
        if (bottom != null)
        {
            bottom.Margin = new Thickness(bottom.Margin.Left, bottom.Margin.Top + 12, bottom.Margin.Right, bottom.Margin.Bottom);
            DockPanel.SetDock(bottom, Dock.Bottom);
            panel.Children.Add(bottom);
        }
        panel.Children.Add(body);
        return panel;
    }

    internal static Window ErrorWindow(Exception ex)
    {
        var text = new TextBox
        {
            Text = ex.ToString(),
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            FontFamily = UiTheme.GetMonoFontFamily()
        };
        var window = Window("ReClass.NET — Error", 660, 360, null);
        var copy = Button("Copy error", async () =>
        {
            if (window.Clipboard != null) await window.Clipboard.SetTextAsync(text.Text);
        });
        var close = PrimaryButton("Close", window.Close);
        close.IsDefault = true;
        window.Content = Panel(text, bottom: RightRow(copy, close));
        return window;
    }

    internal static Task<bool> Confirm(Window owner, string message)
    {
        var window = Window("Confirmation", 440, 165, null);
        window.CanResize = false;
        var yes = PrimaryButton("Yes", () => window.Close(true));
        yes.IsDefault = true;
        var no = Button("No", () => window.Close(false));
        no.IsCancel = true;
        window.Content = Panel(
            new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(message), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center },
            bottom: RightRow(yes, no));
        return window.ShowDialog<bool>(owner);
    }

    internal static async Task<string> Prompt(Window owner, string title, string value)
    {
        var entry = new TextBox { Text = value, VerticalAlignment = VerticalAlignment.Center };
        var window = Window(title, 440, 155, null);
        window.CanResize = false;
        var accept = PrimaryButton("OK", () => window.Close(entry.Text));
        accept.IsDefault = true;
        var cancel = Button("Cancel", window.Close);
        cancel.IsCancel = true;
        window.Content = Panel(entry, bottom: RightRow(accept, cancel));
        window.Opened += (_, _) => { entry.Focus(); entry.SelectAll(); };
        return await window.ShowDialog<string>(owner);
    }

    internal static async Task<T> Choose<T>(Window owner, string title, IEnumerable<T> items, Func<T, string> label) where T : class
    {
        var all = items.ToList();
        var filter = new TextBox { [!TextBox.WatermarkProperty] = UiText.Bind("Filter") };
        var countText = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        countText.Classes.Add("muted");
        var list = new ListBox
        {
            ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<T>((v, _) => new TextBlock { Text = v == null ? null : label(v) })
        };
        var window = Window(title, 560, 440, null);
        void Update()
        {
            var filtered = all.Where(v => label(v).Contains(filter.Text ?? "", StringComparison.OrdinalIgnoreCase)).ToList();
            list.ItemsSource = filtered;
            if (filtered.Count > 0 && (list.SelectedItem is not T current || !filtered.Contains(current)))
                list.SelectedIndex = 0;
            countText[!TextBlock.TextProperty] = UiText.Bind("{0} items", filtered.Count);
        }
        void Accept() { if (list.SelectedItem is T item) window.Close(item); }
        filter.TextChanged += (_, _) => Update();
        filter.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Down && list.ItemCount > 0)
            {
                list.SelectedIndex = Math.Min(list.ItemCount - 1, list.SelectedIndex + 1);
                e.Handled = true;
            }
            else if (e.Key == Key.Up && list.ItemCount > 0)
            {
                list.SelectedIndex = Math.Max(0, list.SelectedIndex - 1);
                e.Handled = true;
            }
        };
        list.DoubleTapped += (_, _) => Accept();
        var ok = PrimaryButton("OK", Accept);
        ok.IsDefault = true;
        var cancel = Button("Cancel", window.Close);
        cancel.IsCancel = true;
        var footer = new DockPanel();
        var buttons = RightRow(ok, cancel);
        DockPanel.SetDock(buttons, Dock.Right);
        footer.Children.Add(buttons);
        footer.Children.Add(countText);
        var listBorder = new Border
        {
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            ClipToBounds = true,
            Child = list
        };
        UiTheme.BindResource(listBorder, Border.BorderBrushProperty, "AppBorderBrush");
        window.Content = Panel(listBorder, filter, footer);
        window.Opened += (_, _) => filter.Focus();
        Update();
        return await window.ShowDialog<T>(owner);
    }

    internal static async Task<string> Open(Window owner, string title, params string[] patterns)
    {
        var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = UiText.Get(title),
            FileTypeFilter = new[] { new FilePickerFileType(UiText.Get(title)) { Patterns = patterns } }
        });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    internal static async Task<string> Save(Window owner, string title, string extension)
    {
        var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = UiText.Get(title),
            DefaultExtension = extension.TrimStart('.'),
            FileTypeChoices = new[] { new FilePickerFileType(UiText.Get(title)) { Patterns = new[] { "*" + extension } } }
        });
        return file?.TryGetLocalPath();
    }
}
