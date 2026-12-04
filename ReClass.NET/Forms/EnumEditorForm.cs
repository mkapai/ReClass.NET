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
        this[!Window.TitleProperty] = UiText.Bind("Edit enumeration"); Width = 620; Height = 460; Icon = Dialogs.AppIcon;
        var name = new TextBox { Text = model.Name, [!TextBox.WatermarkProperty] = UiText.Bind("Name"), Width = 180 };
        var flags = new CheckBox { [!ContentControl.ContentProperty] = UiText.Bind("Flags"), IsChecked = model.UseFlagsMode };
        var size = new ComboBox { ItemTemplate = Dialogs.EnumTemplate, ItemsSource = Enum.GetValues<EnumDescription.UnderlyingTypeSize>(), SelectedItem = model.Size };
        var entries = new TextBox { AcceptsReturn = true, Text = string.Join(Environment.NewLine,model.Values.Select(v => $"{v.Key} = {v.Value}")),
            [!TextBox.WatermarkProperty] = UiText.Bind("One name = value per line") };
        var error = new TextBlock();
        Content = Dialogs.Panel(entries,Dialogs.Row(name,size,flags),Dialogs.Row(Dialogs.Button("Save",() =>
        {
            var data = new Dictionary<string,long>();
            foreach (var line in (entries.Text ?? "").Split('\n',StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var pair = line.Split('=',2,StringSplitOptions.TrimEntries);
                if (pair.Length != 2 || pair[0].Length == 0 || !long.TryParse(pair[1],out var value) || !data.TryAdd(pair[0],value))
                { error[!TextBlock.TextProperty] = UiText.Bind("Invalid entry: {0}", line); return; }
            }
            if (string.IsNullOrWhiteSpace(name.Text)) { error[!TextBlock.TextProperty] = UiText.Bind("Enter a name."); return; }
            model.Name = name.Text;
            model.SetData(flags.IsChecked == true,(EnumDescription.UnderlyingTypeSize)size.SelectedItem,data);
            Close(true);
        }),Dialogs.Button("Cancel",Close),error));
    }
}
