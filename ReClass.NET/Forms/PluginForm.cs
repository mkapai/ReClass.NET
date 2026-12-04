using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using ReClassNET.Plugins;

namespace ReClassNET.Forms;

internal sealed class PluginForm : Window
{
    public PluginForm(PluginManager plugins)
    {
        this[!Window.TitleProperty] = UiText.Bind("Plugins"); Width = 700; Height = 420; Icon = Dialogs.AppIcon;
        var list = new ListBox { ItemsSource = plugins.Plugins.ToList(), ItemTemplate = new FuncDataTemplate<PluginInfo>((p,_) =>
            new TextBlock { Text = $"{p.Name}  {p.FileVersion}  {p.Author}{Environment.NewLine}{p.Description}" }) };
        var core = Program.CoreFunctions;
        var providers = new ComboBox { ItemsSource = core.FunctionProviders.ToList(), SelectedItem = core.CurrentFunctionsProvider };
        providers.SelectionChanged += (_,_) => { if (providers.SelectedItem is string name) core.SetActiveFunctionsProvider(name); };
        Content = Dialogs.Panel(list,bottom: Dialogs.Row(new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Process provider") },providers));
    }
}
