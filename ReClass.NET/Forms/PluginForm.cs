using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using ReClassNET.Plugins;
using ReClassNET.UI;

namespace ReClassNET.Forms;

internal sealed class PluginForm : Window
{
    public PluginForm(PluginManager plugins)
    {
        this[!Window.TitleProperty] = UiText.Bind("Plugins");
        UiTheme.StyleWindow(this);
        Width = 740;
        Height = 460;
        MinWidth = 520;
        MinHeight = 320;

        var pluginItems = plugins.Plugins.ToList();
        var list = new ListBox
        {
            ItemsSource = pluginItems,
            ItemTemplate = new FuncDataTemplate<PluginInfo>((p, _) =>
            {
                if (p == null) return null;
                var title = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    Children =
                    {
                        new TextBlock { Text = p.Name, FontWeight = FontWeight.SemiBold },
                        new TextBlock { Text = $"v{p.FileVersion}", Classes = { "muted" } },
                        new TextBlock { Text = p.Author, Classes = { "muted" } }
                    }
                };
                var desc = new TextBlock { Text = p.Description, TextWrapping = TextWrapping.Wrap };
                desc.Classes.Add("muted");
                return new StackPanel { Spacing = 3, Children = { title, desc } };
            })
        };

        Control body;
        if (pluginItems.Count == 0)
        {
            var empty = new TextBlock
            {
                [!TextBlock.TextProperty] = UiText.Bind("No plugins loaded"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            empty.Classes.Add("muted");
            body = new Border { Classes = { "card" }, Child = empty };
        }
        else
        {
            var border = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                ClipToBounds = true,
                Child = list
            };
            UiTheme.BindResource(border, Border.BorderBrushProperty, "AppBorderBrush");
            body = border;
        }

        var core = Program.CoreFunctions;
        var providers = new ComboBox { ItemsSource = core.FunctionProviders.ToList(), SelectedItem = core.CurrentFunctionsProvider, MinWidth = 180 };
        providers.SelectionChanged += (_, _) => { if (providers.SelectedItem is string name) core.SetActiveFunctionsProvider(name); };

        var close = Dialogs.PrimaryButton("Close", Close);
        close.IsCancel = true;

        var bottom = new DockPanel();
        var right = Dialogs.RightRow(close);
        DockPanel.SetDock(right, Dock.Right);
        bottom.Children.Add(right);
        bottom.Children.Add(Dialogs.Row(
            new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Process provider"), VerticalAlignment = VerticalAlignment.Center },
            providers));

        Content = Dialogs.Panel(body, bottom: bottom);
    }
}
