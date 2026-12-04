using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using ReClassNET.Project;
using ReClassNET.UI;

namespace ReClassNET.Forms;

public sealed class EnumEditorForm : Window
{
    public EnumEditorForm(EnumDescription model)
    {
        this[!Window.TitleProperty] = UiText.Bind("Edit enumeration");
        UiTheme.StyleWindow(this);
        Width = 620;
        Height = 480;
        MinWidth = 480;
        MinHeight = 360;

        var name = new TextBox { Text = model.Name, [!TextBox.WatermarkProperty] = UiText.Bind("Name"), Width = 220 };
        var flags = new CheckBox { [!ContentControl.ContentProperty] = UiText.Bind("Flags"), IsChecked = model.UseFlagsMode };
        var size = new ComboBox { ItemTemplate = Dialogs.EnumTemplate, ItemsSource = Enum.GetValues<EnumDescription.UnderlyingTypeSize>(), SelectedItem = model.Size, MinWidth = 120 };
        var entries = new TextBox
        {
            AcceptsReturn = true,
            FontFamily = UiTheme.GetMonoFontFamily(),
            Text = string.Join(Environment.NewLine, model.Values.Select(v => $"{v.Key} = {v.Value}")),
            [!TextBox.WatermarkProperty] = UiText.Bind("One name = value per line")
        };
        var error = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        UiTheme.BindResource(error, TextBlock.ForegroundProperty, "AppDangerBrush");

        var topCard = new Border
        {
            Classes = { "card" },
            Child = Dialogs.Row(
                new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Name"), VerticalAlignment = VerticalAlignment.Center },
                name, size, flags)
        };

        var saveBtn = Dialogs.PrimaryButton("Save", () =>
        {
            var data = new Dictionary<string, long>();
            foreach (var line in (entries.Text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var pair = line.Split('=', 2, StringSplitOptions.TrimEntries);
                if (pair.Length != 2 || pair[0].Length == 0 || !long.TryParse(pair[1], out var value) || !data.TryAdd(pair[0], value))
                {
                    error[!TextBlock.TextProperty] = UiText.Bind("Invalid entry: {0}", line);
                    return;
                }
            }
            if (string.IsNullOrWhiteSpace(name.Text))
            {
                error[!TextBlock.TextProperty] = UiText.Bind("Enter a name.");
                return;
            }
            model.Name = name.Text;
            model.SetData(flags.IsChecked == true, (EnumDescription.UnderlyingTypeSize)size.SelectedItem, data);
            Close(true);
        });
        saveBtn.IsDefault = true;

        var cancelBtn = Dialogs.Button("Cancel", () => Close(false));
        cancelBtn.IsCancel = true;

        var bottom = new DockPanel();
        var right = Dialogs.RightRow(saveBtn, cancelBtn);
        DockPanel.SetDock(right, Dock.Right);
        bottom.Children.Add(right);
        bottom.Children.Add(error);

        Content = Dialogs.Panel(entries, topCard, bottom);
        Opened += (_, _) => name.Focus();
    }
}
