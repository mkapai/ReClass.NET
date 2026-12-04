using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using ReClassNET.Project;
using ReClassNET.UI;
using ReClassNET.Util;

namespace ReClassNET.Forms;

public sealed class SettingsForm : Window
{
    private sealed record ThemeChoice(string Id, string LabelKey);

    public TabControl SettingsTabControl { get; } = new();

    public SettingsForm(Settings settings, CppTypeMapping types)
    {
        this[!Window.TitleProperty] = UiText.Bind("Settings");
        UiTheme.StyleWindow(this);
        Width = 680;
        Height = 640;
        MinWidth = 540;
        MinHeight = 460;

        var general = Tab("General");
        var colors = Tab("Colors");
        var mapping = Tab("C++ types");

        // --- General Tab ---
        // Note: Keep Language ComboBox as the FIRST ComboBox with ComboBoxItems for DesktopTests compatibility.
        var language = new ComboBox { MinWidth = 180 };
        void UpdateLanguages()
        {
            var system = new ComboBoxItem { [!ContentProperty] = UiText.Bind("System default"), Tag = "" };
            var items = UiText.Instance.Languages.Select(p => new ComboBoxItem { Content = p.DisplayName, Tag = p.Culture })
                .Prepend(system).ToArray();
            language.ItemsSource = items;
            language.SelectedItem = items.FirstOrDefault(item => Equals(item.Tag, settings.InterfaceLanguage)) ?? system;
        }
        UpdateLanguages();
        language.SelectionChanged += (_, _) =>
        {
            if (language.SelectedItem is not ComboBoxItem { Tag: string code } || code == settings.InterfaceLanguage) return;
            settings.InterfaceLanguage = code;
            UiText.Instance.ApplyLanguage(code);
        };

        var themeChoices = new[]
        {
            new ThemeChoice("Dark", "Dark"),
            new ThemeChoice("Light", "Light"),
            new ThemeChoice("System", "System")
        };
        var themeSelector = new ComboBox
        {
            MinWidth = 180,
            ItemsSource = themeChoices,
            ItemTemplate = new FuncDataTemplate<ThemeChoice>((t, _) => t == null ? null : new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(t.LabelKey) }),
            SelectedItem = themeChoices.FirstOrDefault(t => string.Equals(t.Id, settings.AppTheme, StringComparison.OrdinalIgnoreCase)) ?? themeChoices[0]
        };

        var enc = new ComboBox
        {
            MinWidth = 220,
            ItemsSource = Encoding.GetEncodings().Select(e => e.Name).Order().ToList(),
            SelectedItem = settings.RawDataEncoding.WebName
        };
        enc.SelectionChanged += (_, _) =>
        {
            if (enc.SelectedItem is string name) settings.RawDataEncoding = Encoding.GetEncoding(name);
        };

        var appearanceBody = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                LabeledRow("Interface language", Dialogs.Row(language, Dialogs.Button("Reload language packs", () => { UiText.Instance.Reload(settings.InterfaceLanguage); UpdateLanguages(); }))),
                LabeledRow("App Theme", themeSelector),
                LabeledRow("Raw data encoding", enc)
            }
        };
        general.Children.Add(Card("Appearance & Language", appearanceBody));

        var behaviorBody = new StackPanel { Spacing = 6 };
        var displayBody = new StackPanel { Spacing = 6 };
        var commentsBody = new StackPanel { Spacing = 6 };

        var colorBindings = new List<(PropertyInfo Prop, TextBox Input, Border Swatch)>();

        foreach (var p in typeof(Settings).GetProperties().Where(p => p.CanWrite && p.GetSetMethod() != null))
        {
            if (p.Name == nameof(settings.RunAsAdmin) && !OperatingSystem.IsWindows()) continue;
            if (p.PropertyType == typeof(bool))
            {
                var check = new CheckBox
                {
                    [!ContentControl.ContentProperty] = UiText.Bind(Label(p)),
                    IsChecked = (bool)p.GetValue(settings)
                };
                check.IsCheckedChanged += (_, _) =>
                {
                    p.SetValue(settings, check.IsChecked == true);
                    if (p.Name == nameof(settings.StayOnTop))
                    {
                        foreach (var w in GlobalWindowManager.Windows) w.Topmost = settings.StayOnTop;
                    }
                    else if (p.Name == nameof(settings.RandomizeWindowTitle))
                    {
                        Program.MainForm?.RefreshWindowTitle();
                    }
                    Program.MainForm?.InvalidateMemoryView();
                };

                if (p.Name.StartsWith("ShowComment", StringComparison.Ordinal))
                    commentsBody.Children.Add(check);
                else if (p.Name is nameof(settings.ShowNodeAddress) or nameof(settings.ShowNodeOffset) or nameof(settings.ShowNodeText) or nameof(settings.HighlightChangedValues))
                    displayBody.Children.Add(check);
                else
                    behaviorBody.Children.Add(check);
            }
            else if (p.PropertyType == typeof(System.Drawing.Color))
            {
                colorBindings.Add((p, null, null));
            }
        }

        general.Children.Add(Card("Window & Behavior", behaviorBody));
        general.Children.Add(Card("Node Display", displayBody));
        general.Children.Add(Card("Comments", commentsBody));

        if (OperatingSystem.IsWindows() && PathUtil.LauncherExecutablePath is { } launcher)
        {
            general.Children.Add(Card("File Associations", Dialogs.Row(
                Dialogs.Button("Associate .rcnet files", () => WinUtil.RunElevated(launcher, "-registerfileext")),
                Dialogs.Button("Remove association", () => WinUtil.RunElevated(launcher, "-unregisterfileext")))));
        }

        // --- Colors Tab ---
        var colorListPanel = new StackPanel { Spacing = 8 };
        var activeColorRows = new List<(PropertyInfo Prop, TextBox Input, Border Swatch)>();

        void RefreshColorInputs()
        {
            foreach (var (prop, input, swatch) in activeColorRows)
            {
                var c = (System.Drawing.Color)prop.GetValue(settings);
                var hex = $"#{c.ToArgb():X8}";
                if (input.Text != hex) input.Text = hex;
                swatch.Background = new SolidColorBrush(Color.FromArgb(c.A, c.R, c.G, c.B));
            }
            Program.MainForm?.InvalidateMemoryView();
        }

        themeSelector.SelectionChanged += (_, _) =>
        {
            if (themeSelector.SelectedItem is not ThemeChoice choice || string.Equals(choice.Id, settings.AppTheme, StringComparison.OrdinalIgnoreCase)) return;
            settings.AppTheme = choice.Id;
            UiTheme.ApplyTheme(choice.Id, settings, syncCanvasIfPreset: true);
            RefreshColorInputs();
        };

        void SyncThemeSelector()
        {
            var match = themeChoices.FirstOrDefault(t => string.Equals(t.Id, settings.AppTheme, StringComparison.OrdinalIgnoreCase));
            if (match != null && !Equals(themeSelector.SelectedItem, match))
                themeSelector.SelectedItem = match;
        }
        UiTheme.ThemeChanged += SyncThemeSelector;
        Closed += (_, _) => UiTheme.ThemeChanged -= SyncThemeSelector;

        void ApplyPresetAndTheme(ThemeColorPreset preset, string themeId)
        {
            UiTheme.ApplyColorPreset(settings, preset);
            settings.AppTheme = themeId;
            UiTheme.ApplyTheme(themeId, settings, syncCanvasIfPreset: false);
            SyncThemeSelector();
            RefreshColorInputs();
        }

        var presetRow = Dialogs.Row(
            Dialogs.Button("Modern Dark", () => ApplyPresetAndTheme(ThemeColorPreset.ModernDark, "Dark")),
            Dialogs.Button("Modern Light", () => ApplyPresetAndTheme(ThemeColorPreset.ModernLight, "Light")),
            Dialogs.Button("Classic", () => ApplyPresetAndTheme(ThemeColorPreset.Classic, "Light")));
        colors.Children.Add(Card("Color presets", presetRow));

        foreach (var (p, _, _) in colorBindings)
        {
            var color = (System.Drawing.Color)p.GetValue(settings);
            var swatch = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(5),
                BorderThickness = new Thickness(1),
                Background = new SolidColorBrush(Color.FromArgb(color.A, color.R, color.G, color.B)),
                VerticalAlignment = VerticalAlignment.Center
            };
            UiTheme.BindResource(swatch, Border.BorderBrushProperty, "AppBorderBrush");

            var input = new TextBox
            {
                Text = $"#{color.ToArgb():X8}",
                Width = 140,
                FontFamily = UiTheme.GetMonoFontFamily()
            };
            input.TextChanged += (_, _) =>
            {
                if (Color.TryParse(input.Text, out var c))
                {
                    p.SetValue(settings, System.Drawing.Color.FromArgb(c.A, c.R, c.G, c.B));
                    swatch.Background = new SolidColorBrush(c);
                    Program.MainForm?.InvalidateMemoryView();
                }
            };
            activeColorRows.Add((p, input, swatch));

            var label = new TextBlock
            {
                [!TextBlock.TextProperty] = UiText.Bind(Label(p)),
                Width = 200,
                VerticalAlignment = VerticalAlignment.Center
            };
            colorListPanel.Children.Add(Dialogs.Row(label, swatch, input));
        }
        colors.Children.Add(Card("Colors", colorListPanel));

        // --- C++ Types Tab ---
        var mappingPanel = new StackPanel { Spacing = 8 };
        foreach (var p in typeof(CppTypeMapping).GetProperties().Where(p => p.CanWrite && p.PropertyType == typeof(string)))
        {
            var field = new TextBox
            {
                Text = (string)p.GetValue(types),
                Width = 240,
                FontFamily = UiTheme.GetMonoFontFamily()
            };
            field.TextChanged += (_, _) => p.SetValue(types, field.Text ?? "");
            mappingPanel.Children.Add(LabeledRow(Label(p), field));
        }
        mapping.Children.Add(Card("C++ types", mappingPanel));

        var closeBtn = Dialogs.PrimaryButton("Close", Close);
        closeBtn.IsCancel = true;
        Content = Dialogs.Panel(SettingsTabControl, bottom: Dialogs.RightRow(closeBtn));
    }

    private StackPanel Tab(string name)
    {
        var stack = new StackPanel { Spacing = 12, Margin = new Thickness(4, 10) };
        SettingsTabControl.Items.Add(new TabItem
        {
            [!TabItem.HeaderProperty] = UiText.Bind(name),
            Content = new ScrollViewer { Content = stack }
        });
        return stack;
    }

    private static Border Card(string titleKey, Control content)
    {
        var title = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(titleKey) };
        title.Classes.Add("section-title");
        return new Border
        {
            Classes = { "card" },
            Child = new StackPanel
            {
                Spacing = 10,
                Children = { title, content }
            }
        };
    }

    private static StackPanel LabeledRow(string labelKey, Control control) => Dialogs.Row(
        new TextBlock
        {
            [!TextBlock.TextProperty] = UiText.Bind(labelKey),
            Width = 175,
            VerticalAlignment = VerticalAlignment.Center
        },
        control);

    private static string Label(PropertyInfo p) => Regex.Replace(p.Name, "(?<=[a-z])(?=[A-Z])", " ");
}
