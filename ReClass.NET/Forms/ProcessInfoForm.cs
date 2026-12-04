using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using ReClassNET.Memory;
using ReClassNET.UI;

namespace ReClassNET.Forms;

public sealed class ProcessInfoForm : Window
{
    public ProcessInfoForm(RemoteProcess process)
    {
        this[!Window.TitleProperty] = UiText.Bind("Modules and sections"); Width = 920; Height = 580; Icon = Dialogs.AppIcon;
        var modules = new ListBox { ItemTemplate = new FuncDataTemplate<Module>((m,_) => new TextBlock
            { Text = $"{m.Start:X} – {m.End:X}    {m.Name}    {m.Path}" }) };
        var sections = new ListBox { ItemTemplate = new FuncDataTemplate<Section>((s,_) => new TextBlock
            { Text = $"{s.Start:X} – {s.End:X}    {s.Name}    {s.Protection}    {s.Category}    {s.ModuleName}" }) };
        var tabs = new TabControl { Items = { new TabItem { [!TabItem.HeaderProperty] = UiText.Bind("Modules"), Content = modules }, new TabItem { [!TabItem.HeaderProperty] = UiText.Bind("Sections"), Content = sections } } };
        IntPtr? Address() => tabs.SelectedIndex == 0 ? (modules.SelectedItem as Module)?.Start : (sections.SelectedItem as Section)?.Start;
        void NewClass() { if (Address() is { } a) LinkedWindowFeatures.CreateClassAtAddress(a,true); }
        void Refresh() { process.UpdateProcessInformations(); modules.ItemsSource = process.Modules.ToList(); sections.ItemsSource = process.Sections.ToList(); }
        modules.DoubleTapped += (_, _) => NewClass(); sections.DoubleTapped += (_, _) => NewClass();
        Content = Dialogs.Panel(tabs,bottom: Dialogs.Row(Dialogs.Button("Refresh", Refresh),Dialogs.Button("Create class",NewClass),
            Dialogs.Button("Set class address",() => { if (Address() is { } a) LinkedWindowFeatures.SetCurrentClassAddress(a); }),
            Dialogs.Button("Dump…",async () =>
            {
                var item = tabs.SelectedIndex == 0 ? modules.SelectedItem : sections.SelectedItem;
                if (item == null) return;
                try
                {
                    if (await Dialogs.Save(this,"Dump memory",".bin") is not { } path) return;
                    using var file = File.Create(path);
                    if (item is Module m) Dumper.DumpModule(process,m,file);
                    else Dumper.DumpSection(process,(Section)item,file);
                }
                catch (Exception ex) { Program.Logger.Log(ex); }
            })));
        Opened += (_, _) => Refresh();
    }
}
