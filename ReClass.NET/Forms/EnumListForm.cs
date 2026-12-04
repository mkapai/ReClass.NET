using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using ReClassNET.Project;

namespace ReClassNET.Forms;

public sealed class EnumListForm : Window
{
    public EnumListForm(ReClassNetProject project)
    {
        this[!Window.TitleProperty] = UiText.Bind("Enumerations"); Width = 540; Height = 410; Icon = Dialogs.AppIcon;
        var list = new ListBox { ItemTemplate = new FuncDataTemplate<EnumDescription>((e,_) => new TextBlock { Text = e.Name }) };
        void Refresh() => list.ItemsSource = project.Enums.ToList();
        async void Edit(bool create)
        {
            var item = create ? EnumDescription.Default : list.SelectedItem as EnumDescription;
            if (item == null) return;
            if (await new EnumEditorForm(item).ShowDialog<bool>(this) && create) project.AddEnum(item);
            Refresh();
        }
        list.DoubleTapped += (_, _) => Edit(false);
        Content = Dialogs.Panel(list,bottom: Dialogs.Row(Dialogs.Button("New",() => Edit(true)),Dialogs.Button("Edit",() => Edit(false)),
            Dialogs.Button("Remove",() =>
            {
                try { if (list.SelectedItem is EnumDescription e) project.RemoveEnum(e); Refresh(); }
                catch (Exception ex) { Program.Logger.Log(ex); }
            })));
        Refresh();
    }
}
