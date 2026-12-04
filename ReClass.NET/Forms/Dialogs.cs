using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;

namespace ReClassNET.Forms;

internal static class Dialogs
{
    internal static Window Window(string title, double width, double height, Control content) => new()
    {
        [!Avalonia.Controls.Window.TitleProperty] = UiText.Bind(title), Width = width, Height = height, Content = content,
        WindowStartupLocation = WindowStartupLocation.CenterOwner,
        Icon = AppIcon, Topmost = Program.Settings?.StayOnTop == true
    };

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

    internal static StackPanel Row(params Control[] children)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (var child in children) row.Children.Add(child);
        return row;
    }

    internal static DockPanel Panel(Control body, Control top = null, Control bottom = null)
    {
        var panel = new DockPanel { Margin = new Thickness(10) };
        if (top != null) { DockPanel.SetDock(top, Dock.Top); panel.Children.Add(top); }
        if (bottom != null) { DockPanel.SetDock(bottom, Dock.Bottom); panel.Children.Add(bottom); }
        panel.Children.Add(body);
        return panel;
    }

    internal static Window ErrorWindow(Exception ex)
    {
        var text = new TextBox { Text = ex.ToString(), IsReadOnly = true, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true };
        var window = Window("ReClass.NET — Error", 620, 320, null);
        window.Content = Panel(text, bottom: Button("Close", window.Close));
        return window;
    }

    internal static Task<bool> Confirm(Window owner, string message)
    {
        var window = Window("Confirmation", 460, 150, null);
        window.Content = Panel(new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(message), TextWrapping = TextWrapping.Wrap },
            bottom: Row(Button("Yes", () => window.Close(true)), Button("No", () => window.Close(false))));
        return window.ShowDialog<bool>(owner);
    }

    internal static async Task<string> Prompt(Window owner, string title, string value)
    {
        var entry = new TextBox { Text = value };
        var window = Window(title, 430, 145, null);
        var accept = Button("OK", () => window.Close(entry.Text));
        accept.IsDefault = true;
        window.Content = Panel(entry, bottom: Row(accept, Button("Cancel", window.Close)));
        window.Opened += (_, _) => { entry.Focus(); entry.SelectAll(); };
        return await window.ShowDialog<string>(owner);
    }

    internal static async Task<T> Choose<T>(Window owner, string title, IEnumerable<T> items, Func<T,string> label) where T : class
    {
        var all = items.ToList();
        var filter = new TextBox { [!TextBox.WatermarkProperty] = UiText.Bind("Filter") };
        var list = new ListBox { ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<T>((v, _) => new TextBlock { Text = v == null ? null : label(v) }) };
        var window = Window(title, 560, 420, null);
        void Update() => list.ItemsSource = all.Where(v => label(v).Contains(filter.Text ?? "", StringComparison.OrdinalIgnoreCase)).ToList();
        void Accept() { if (list.SelectedItem is T item) window.Close(item); }
        filter.TextChanged += (_, _) => Update();
        list.DoubleTapped += (_, _) => Accept();
        var ok = Button("OK", Accept);
        ok.IsDefault = true;
        window.Content = Panel(list, filter, Row(ok, Button("Cancel", window.Close)));
        Update();
        return await window.ShowDialog<T>(owner);
    }

    internal static async Task<string> Open(Window owner, string title, params string[] patterns)
    {
        var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = UiText.Get(title), FileTypeFilter = new[] { new FilePickerFileType(UiText.Get(title)) { Patterns = patterns } }
        });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    internal static async Task<string> Save(Window owner, string title, string extension)
    {
        var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = UiText.Get(title), DefaultExtension = extension.TrimStart('.'),
            FileTypeChoices = new[] { new FilePickerFileType(UiText.Get(title)) { Patterns = new[] { "*" + extension } } }
        });
        return file?.TryGetLocalPath();
    }
}
