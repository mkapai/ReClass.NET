using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using ReClassNET.Memory;

namespace ReClassNET.Forms;

public sealed class NamedAddressesForm : Window
{
    public NamedAddressesForm(RemoteProcess process)
    {
        this[!Window.TitleProperty] = UiText.Bind("Named addresses"); Width = 590; Height = 440; Icon = Dialogs.AppIcon;
        var list = new ListBox { ItemTemplate = new FuncDataTemplate<KeyValuePair<IntPtr,string>>((p,_) => new TextBlock { Text = $"{p.Key:X}    {p.Value}" }) };
        var address = new TextBox { [!TextBox.WatermarkProperty] = UiText.Bind("Address"), Width = 145 };
        var name = new TextBox { [!TextBox.WatermarkProperty] = UiText.Bind("Name"), Width = 150 };
        void Refresh() => list.ItemsSource = process.NamedAddresses.OrderBy(p => p.Key).ToList();
        Content = Dialogs.Panel(list,bottom: Dialogs.Row(address,name,Dialogs.Button("Add",() =>
        {
            if (string.IsNullOrWhiteSpace(name.Text) || string.IsNullOrWhiteSpace(address.Text)) return;
            try { process.NamedAddresses[process.ParseAddress(address.Text)] = name.Text; Refresh(); }
            catch (Exception ex) { Program.Logger.Log(ex); }
        }),Dialogs.Button("Remove",() =>
        { if (list.SelectedItem is KeyValuePair<IntPtr,string> p) { process.NamedAddresses.Remove(p.Key); Refresh(); } })));
        Refresh();
    }
}
