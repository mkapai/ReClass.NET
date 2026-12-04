using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.VisualTree;
using ReClassNET;
using ReClassNET.CodeGenerator;
using ReClassNET.Core;
using ReClassNET.Debugger;
using ReClassNET.Memory;
using ReClassNET.MemoryScanner;
using ReClassNET.Controls;
using ReClassNET.Forms;
using ReClassNET.Logger;
using ReClassNET.Nodes;
using ReClassNET.Project;
using ReClassNET.UI;
using ReClassNET.Util;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(ReClassNET_Tests.UI.DesktopTestApplication))]

namespace ReClassNET_Tests.UI;

public sealed class DesktopTestApplication : Application
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<DesktopTestApplication>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions());
    public override void Initialize()
    {
        Styles.Add(UiTheme.CreateFluentTheme());
        UiTheme.RegisterResources(Resources);
        Styles.Add(UiTheme.CreateAppStyles());
    }
}

public class DesktopTests
{
    [AvaloniaFact]
    public void LanguagePacksReloadOpenWindowsAndFallBackToEnglishPerEntry()
    {
        var settings = new Settings { InterfaceLanguage = "en" };
        var window = new SettingsForm(settings, new CppTypeMapping());
        var project = new ProjectView();
        var otherWindow = new Window { Content = project };
        var directory = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "Languages"));
        var path = Path.Combine(directory.FullName, $"ui-test-{Guid.NewGuid():N}.json");
        window.Show();
        otherWindow.Show();
        try
        {
            var reload = window.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, "Reload language packs"));
            var selector = window.GetVisualDescendants().OfType<ComboBox>().First(c => c.SelectedItem is ComboBoxItem);
            void Reload() => reload.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            void Select(string culture) => selector.SelectedItem = selector.Items.Cast<ComboBoxItem>().Single(i => Equals(i.Tag, culture));
            var classes = (TreeViewItem)project.Items[0];
            var enums = (TreeViewItem)project.Items[1];
            Reload();
            Select("zh-Hans");
            Assert.Equal("zh-Hans", settings.InterfaceLanguage);
            Assert.Equal("设置", window.Title);
            Assert.Equal("类", classes.Header);
            Assert.Equal("枚举", enums.Header);

            File.WriteAllText(path, """{"culture":"zh-Hans","displayName":"测试包","strings":{"Classes":"自定义类","Settings":" "}}""");
            Reload();
            Assert.Equal("自定义类", classes.Header);
            Assert.Equal("Enumerations", enums.Header);
            Assert.Equal("Settings", window.Title);
            File.WriteAllText(path, """{"culture":"fr","displayName":"Français","strings":{"Classes":"Classes du projet"}}""");
            Reload();
            Select("fr");
            Assert.Equal("Classes du projet", classes.Header);
            Assert.Equal("Enumerations", enums.Header);
            Select("en");
            Assert.Equal("Classes", classes.Header);
        }
        finally
        {
            File.Delete(path);
            otherWindow.Close();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void NodeIconsAreAvailableAsAvaloniaImages()
    {
        var node = new Int32Node();
        node.GetUserInterfaceInfo(out var name,out var icon);
        Assert.False(string.IsNullOrEmpty(name));
        Assert.True(icon.Size.Width > 0);
        Assert.True(icon.Size.Height > 0);
    }

    [AvaloniaFact]
    public void ToolWindowsOpenAndCloseWithTheNativeCore()
    {
        using var core = new CoreFunctionsManager();
        using var process = new RemoteProcess(core);
        using var project = new ReClassNetProject();
        var windows = new Window[]
        {
            new SettingsForm(new Settings(), project.TypeMapping),
            new EnumListForm(project), new EnumEditorForm(EnumDescription.Default),
            new NamedAddressesForm(process), new ScannerForm(process), new ProcessInfoForm(process)
        };
        foreach (var window in windows)
        {
            window.Show();
            try { Assert.True(window.IsVisible); }
            finally { window.Close(); }
        }
    }

    [AvaloniaFact]
    public void ProjectTreeDisplaysClassesAndEnumsAndSelectsTheOriginalClass()
    {
        var tree = new ProjectView();
        var window = new Window { Content = tree, Width = 220, Height = 400 };
        window.Show();
        try
        {
            var node = ClassNode.Create();
            tree.AddClass(node);
            var enumType = new EnumDescription { Name = "VisibleEnum" };
            tree.AddEnum(enumType);
            tree.SelectedClass = node;
            Assert.Same(node,tree.SelectedClass);
            window.UpdateLayout();
            var labels = tree.GetVisualDescendants().OfType<TextBlock>()
                .Where(label => label.IsEffectivelyVisible && label.Bounds.Width > 0 && label.Bounds.Height > 0)
                .Select(label => label.Text).ToArray();
            Assert.Contains("Classes", labels);
            Assert.Contains(node.Name, labels);
            Assert.Contains("Enumerations", labels);
            Assert.Contains(enumType.Name, labels);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void MemoryRecordResolveAddressNotifiesAddressStr()
    {
        using var core = new CoreFunctionsManager();
        using var process = new RemoteProcess(core);
        var record = new MemoryRecord { AddressOrOffset = new IntPtr(0x123456) };
        var notified = new List<string>();
        record.PropertyChanged += (_, e) => notified.Add(e.PropertyName);

        record.ResolveAddress(process);

        Assert.Contains(nameof(MemoryRecord.AddressStr), notified);
        Assert.Equal(new IntPtr(0x123456).ToString(Constants.AddressHexFormat), record.AddressStr);
    }

    [AvaloniaFact]
    public void SettingsFormCheckboxesAndThemeDoNotThrowWithoutMainForm()
    {
        var settings = new Settings();
        var form = new SettingsForm(settings, new CppTypeMapping());
        form.Show();
        try
        {
            foreach (var check in form.GetVisualDescendants().OfType<CheckBox>())
            {
                check.IsChecked = !(check.IsChecked ?? false);
            }
            UiTheme.ApplyTheme("Light", settings, syncCanvasIfPreset: true);
            Assert.Equal(System.Drawing.Color.FromArgb(250, 251, 253).ToArgb(), settings.BackgroundColor.ToArgb());
            UiTheme.ApplyTheme("Dark", settings, syncCanvasIfPreset: true);
            Assert.Equal(System.Drawing.Color.FromArgb(24, 26, 32).ToArgb(), settings.BackgroundColor.ToArgb());
        }
        finally { form.Close(); }
    }

    [AvaloniaFact]
    public void SettingsSerializerPersistsAppThemeEncodingAndPluginColor()
    {
        var path = Path.Combine(Path.GetTempPath(), $"reclass-settings-{Guid.NewGuid():N}.xml");
        try
        {
            var original = new Settings
            {
                AppTheme = "Light",
                RawDataEncoding = Encoding.UTF8,
                PluginColor = System.Drawing.Color.FromArgb(255, 10, 20, 30)
            };
            SettingsSerializer.Save(original, path);

            var loaded = SettingsSerializer.Load(path);
            Assert.Equal("Light", loaded.AppTheme);
            Assert.Equal(Encoding.UTF8.WebName, loaded.RawDataEncoding.WebName);
            Assert.Equal(System.Drawing.Color.FromArgb(255, 10, 20, 30).ToArgb(), loaded.PluginColor.ToArgb());
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [AvaloniaFact]
    public void ChinesePackKeepsComputerScienceTypeNamesInEnglish()
    {
        UiText.Instance.Reload("zh-Hans");
        try
        {
            Assert.Equal("Text8", UiText.Get("Text8"));
            Assert.Equal("Matrix3x3", UiText.Get("Matrix3x3"));
            Assert.Equal("Hex16Node", UiText.Get("Hex16Node"));
            Assert.Equal("Int32", UiText.Get("Int32"));
            Assert.Equal(nameof(Utf8TextNode), UiText.Get(nameof(Utf8TextNode)));
            foreach (var type in NodeTypesBuilder.Types)
            {
                var node = BaseNode.CreateInstanceFromType(type, false);
                node.GetUserInterfaceInfo(out var label, out _);
                Assert.Equal(label, UiText.Get(label));
            }
            Assert.Equal("设置", UiText.Get("Settings"));
            Assert.Equal("类", UiText.Get("Classes"));
            Assert.Equal("枚举", UiText.Get("Enumerations"));
        }
        finally { UiText.Instance.Reload("en"); }
    }

    [AvaloniaFact]
    public void FoundCodeAndCodeFormsOpenAndCloseCleanly()
    {
        using var core = new CoreFunctionsManager();
        using var process = new RemoteProcess(core);
        var found = new FoundCodeForm(process, new IntPtr(0x1000), HardwareBreakpointTrigger.Write);
        var code = new CodeForm(new CppCodeGenerator(new CppTypeMapping()), Array.Empty<ClassNode>(), Array.Empty<EnumDescription>(), new NullLogger());
        found.Show();
        code.Show();
        try
        {
            Assert.True(found.IsVisible);
            Assert.True(code.IsVisible);
        }
        finally
        {
            found.Close();
            code.Close();
        }
    }

    [AvaloniaFact]
    public void LegacyClassicWhiteCanvasSyncsWithAppThemeWhileCustomColorsStayIntact()
    {
        var legacy = new Settings();
        UiTheme.ApplyColorPreset(legacy, ThemeColorPreset.Classic);

        UiTheme.ApplyTheme("Dark", legacy, syncCanvasIfPreset: true);
        Assert.Equal(System.Drawing.Color.FromArgb(24, 26, 32).ToArgb(), legacy.BackgroundColor.ToArgb());

        UiTheme.ApplyTheme("Light", legacy, syncCanvasIfPreset: true);
        Assert.Equal(System.Drawing.Color.FromArgb(250, 251, 253).ToArgb(), legacy.BackgroundColor.ToArgb());

        var custom = new Settings { BackgroundColor = System.Drawing.Color.FromArgb(255, 16, 32, 48) };
        UiTheme.ApplyTheme("Dark", custom, syncCanvasIfPreset: true);
        Assert.Equal(System.Drawing.Color.FromArgb(255, 16, 32, 48).ToArgb(), custom.BackgroundColor.ToArgb());
    }

    [AvaloniaFact]
    public void ThemeSwitchUpdatesDynamicResourcesAndPresetsSwitchAppTheme()
    {
        var sidebar = new Border();
        UiTheme.BindResource(sidebar, Border.BackgroundProperty, "AppSidebarBg");
        var window = new Window { Content = sidebar };
        UiTheme.StyleWindow(window);
        window.Show();
        var settings = new Settings();
        var settingsForm = new SettingsForm(settings, new CppTypeMapping());
        settingsForm.Show();
        try
        {
            UiTheme.ApplyTheme("Dark");
            Assert.Equal(Color.Parse("#14161B"), ((ISolidColorBrush)window.Background).Color);
            Assert.Equal(Color.Parse("#181B22"), ((ISolidColorBrush)sidebar.Background).Color);

            UiTheme.ApplyTheme("Light");
            Assert.Equal(Color.Parse("#F5F7FA"), ((ISolidColorBrush)window.Background).Color);
            Assert.Equal(Color.Parse("#FFFFFF"), ((ISolidColorBrush)sidebar.Background).Color);

            UiTheme.ApplyTheme("Dark");
            Assert.Equal(Color.Parse("#14161B"), ((ISolidColorBrush)window.Background).Color);
            Assert.Equal(Color.Parse("#181B22"), ((ISolidColorBrush)sidebar.Background).Color);

            settingsForm.SettingsTabControl.SelectedIndex = 1;
            settingsForm.UpdateLayout();

            void ClickPreset(string label)
            {
                var btn = settingsForm.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, label));
                btn.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            }

            ClickPreset("Modern Light");
            Assert.Equal("Light", settings.AppTheme);
            Assert.Equal(ThemeVariant.Light, Application.Current.ActualThemeVariant);
            Assert.Equal(System.Drawing.Color.FromArgb(250, 251, 253).ToArgb(), settings.BackgroundColor.ToArgb());
            Assert.Equal(Color.Parse("#FFFFFF"), ((ISolidColorBrush)sidebar.Background).Color);

            ClickPreset("Classic");
            Assert.Equal("Light", settings.AppTheme);
            Assert.Equal(ThemeVariant.Light, Application.Current.ActualThemeVariant);
            Assert.Equal(System.Drawing.Color.FromArgb(255, 255, 255).ToArgb(), settings.BackgroundColor.ToArgb());

            ClickPreset("Modern Dark");
            Assert.Equal("Dark", settings.AppTheme);
            Assert.Equal(ThemeVariant.Dark, Application.Current.ActualThemeVariant);
            Assert.Equal(System.Drawing.Color.FromArgb(24, 26, 32).ToArgb(), settings.BackgroundColor.ToArgb());
            Assert.Equal(Color.Parse("#181B22"), ((ISolidColorBrush)sidebar.Background).Color);
        }
        finally
        {
            settingsForm.Close();
            window.Close();
        }
    }
}
