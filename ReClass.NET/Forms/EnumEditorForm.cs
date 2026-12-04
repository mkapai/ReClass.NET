using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using ReClassNET.Project;

namespace ReClassNET.Forms;

public sealed class EnumEditorForm : Window
{
    public EnumEditorForm(EnumDescription model)
    {
        Title = "Edit enumeration"; Width = 620; Height = 460; Icon = Dialogs.AppIcon;
        var name = new TextBox { Text = model.Name, Watermark = "Name", Width = 180 };
        var flags = new CheckBox { Content = "Flags", IsChecked = model.UseFlagsMode };
        var size = new ComboBox { ItemsSource = Enum.GetValues<EnumDescription.UnderlyingTypeSize>(), SelectedItem = model.Size };
        var entries = new TextBox { AcceptsReturn = true, Text = string.Join(Environment.NewLine,model.Values.Select(v => $"{v.Key} = {v.Value}")),
            Watermark = "One name = value per line" };
        var error = new TextBlock();
        Content = Dialogs.Panel(entries,Dialogs.Row(name,size,flags),Dialogs.Row(Dialogs.Button("Save",() =>
        {
            var data = new Dictionary<string,long>();
            foreach (var line in (entries.Text ?? "").Split('\n',StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var pair = line.Split('=',2,StringSplitOptions.TrimEntries);
                if (pair.Length != 2 || pair[0].Length == 0 || !long.TryParse(pair[1],out var value) || !data.TryAdd(pair[0],value))
                { error.Text = "Invalid entry: " + line; return; }
            }
            if (string.IsNullOrWhiteSpace(name.Text)) { error.Text = "Enter a name."; return; }
            model.Name = name.Text;
            model.SetData(flags.IsChecked == true,(EnumDescription.UnderlyingTypeSize)size.SelectedItem,data);
            Close(true);
        }),Dialogs.Button("Cancel",Close),error));
    }
}
