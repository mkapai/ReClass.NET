using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using ReClassNET.Memory;

namespace ReClassNET.Forms;

public sealed class ProcessBrowserForm : Window
{
    private readonly CheckBox symbols = new() { [!ContentControl.ContentProperty] = UiText.Bind("Load symbols"), IsVisible = OperatingSystem.IsWindows() };
    public bool LoadSymbols => symbols.IsChecked == true;
    public ProcessBrowserForm(string previous)
    {
        this[!Window.TitleProperty] = UiText.Bind("Attach to process"); Icon = Dialogs.AppIcon; Width = 780; Height = 520;
        var filter = new TextBox { [!TextBox.WatermarkProperty] = UiText.Bind("Filter by name, PID or path") };
        var list = new ListBox { ItemTemplate = new FuncDataTemplate<ProcessInfo>((p, _) => p is null ? null : Dialogs.Row(
            new Image { Width = 16, Height = 16, Source = p.Icon }, new TextBlock { Text = $"{p.Id,7}   {p.Name}   {p.Path}" })) };
        var hide = new CheckBox { [!ContentControl.ContentProperty] = UiText.Bind("Hide common processes") };
        var processes = Program.CoreFunctions.EnumerateProcesses().OrderBy(p => p.Name).ToList();
        var common = new[] { "system","svchost.exe","services.exe","wininit.exe","csrss.exe","lsass.exe","winlogon.exe","dwm.exe" };
        void Filter() => list.ItemsSource = processes.Where(p => (hide.IsChecked != true || !common.Contains(p.Name,StringComparer.OrdinalIgnoreCase)) &&
            $"{p.Id} {p.Name} {p.Path}".Contains(filter.Text ?? "",StringComparison.OrdinalIgnoreCase)).ToList();
        void Accept() { if (list.SelectedItem is ProcessInfo p) Close(p); }
        Filter(); list.SelectedItem = processes.FirstOrDefault(p => p.Name == previous);
        filter.TextChanged += (_, _) => Filter(); hide.IsCheckedChanged += (_, _) => Filter();
        list.DoubleTapped += (_, _) => Accept();
        var attach = Dialogs.Button("Attach",Accept); attach.IsDefault = true;
        Content = Dialogs.Panel(list,filter,Dialogs.Row(attach,Dialogs.Button("Refresh", () =>
        { processes = Program.CoreFunctions.EnumerateProcesses().OrderBy(p => p.Name).ToList(); Filter(); }),hide,symbols));
    }
}
