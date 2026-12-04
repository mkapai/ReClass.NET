using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Themes.Fluent;
using Avalonia.VisualTree;
using ReClassNET;
using ReClassNET.Core;
using ReClassNET.Memory;
using ReClassNET.Controls;
using ReClassNET.Forms;
using ReClassNET.Nodes;
using ReClassNET.Project;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(ReClassNET_Tests.UI.DesktopTestApplication))]

namespace ReClassNET_Tests.UI;

public sealed class DesktopTestApplication : Application
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<DesktopTestApplication>()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions());
    public override void Initialize() => Styles.Add(new FluentTheme());
}

public class DesktopTests
{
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
}
