using System;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using ReClassNET.Project;
using ReClassNET.Util;

namespace ReClassNET.Forms;

public sealed class SettingsForm : Window
{
    public TabControl SettingsTabControl { get; } = new();
    public SettingsForm(Settings settings, CppTypeMapping types)
    {
        this[!Window.TitleProperty] = UiText.Bind("Settings"); Width = 620; Height = 590; Icon = Dialogs.AppIcon;
        var general = Tab("General"); var colors = Tab("Colors"); var mapping = Tab("C++ types");
        var language = new ComboBox();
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
        general.Children.Add(Dialogs.Row(new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Interface language") }, language,
            Dialogs.Button("Reload language packs", () => { UiText.Instance.Reload(settings.InterfaceLanguage); UpdateLanguages(); })));
        foreach (var p in typeof(Settings).GetProperties().Where(p => p.CanWrite && p.GetSetMethod() != null))
        {
            if (p.Name == nameof(settings.RunAsAdmin) && !OperatingSystem.IsWindows()) continue;
            if (p.PropertyType == typeof(bool))
            {
                var check = new CheckBox { [!ContentControl.ContentProperty] = UiText.Bind(Label(p)), IsChecked = (bool)p.GetValue(settings) };
                check.IsCheckedChanged += (_, _) => { p.SetValue(settings, check.IsChecked == true); Program.MainForm.Topmost = settings.StayOnTop; };
                general.Children.Add(check);
            }
            if (p.PropertyType == typeof(System.Drawing.Color))
            {
                var color = (System.Drawing.Color)p.GetValue(settings);
                var input = AddField(colors,Label(p),$"#{color.ToArgb():X8}");
                input.TextChanged += (_, _) => { if (Color.TryParse(input.Text,out var c)) p.SetValue(settings,System.Drawing.Color.FromArgb(c.A,c.R,c.G,c.B)); };
            }
        }
        var enc = new ComboBox { ItemsSource = Encoding.GetEncodings().Select(e => e.Name).Order().ToList(), SelectedItem = settings.RawDataEncoding.WebName };
        enc.SelectionChanged += (_,_) => { if (enc.SelectedItem is string name) settings.RawDataEncoding = Encoding.GetEncoding(name); };
        general.Children.Add(Dialogs.Row(new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Raw data encoding") },enc));
        if (OperatingSystem.IsWindows() && PathUtil.LauncherExecutablePath is { } launcher)
            general.Children.Add(Dialogs.Row(Dialogs.Button("Associate .rcnet files", () => WinUtil.RunElevated(launcher,"-registerfileext")),
                Dialogs.Button("Remove association", () => WinUtil.RunElevated(launcher,"-unregisterfileext"))));
        foreach (var p in typeof(CppTypeMapping).GetProperties().Where(p => p.CanWrite && p.PropertyType == typeof(string)))
        {
            var field = AddField(mapping,Label(p),(string)p.GetValue(types));
            field.TextChanged += (_, _) => p.SetValue(types,field.Text ?? "");
        }
        Content = Dialogs.Panel(SettingsTabControl,bottom: Dialogs.Button("Close",Close));
    }
    private StackPanel Tab(string name)
    {
        var stack = new StackPanel { Spacing=6, Margin=new Thickness(8) };
        SettingsTabControl.Items.Add(new TabItem { [!TabItem.HeaderProperty] = UiText.Bind(name),Content = new ScrollViewer { Content=stack } });
        return stack;
    }
    private static string Label(PropertyInfo p) => Regex.Replace(p.Name,"(?<=[a-z])(?=[A-Z])"," ");
    private static TextBox AddField(StackPanel parent,string label,string value)
    {
        var input = new TextBox { Text=value, Width=220 };
        parent.Children.Add(Dialogs.Row(new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(label),Width=185 },input));
        return input;
    }
}
