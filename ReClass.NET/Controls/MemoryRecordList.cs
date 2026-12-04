using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using ReClassNET.Memory;
using ReClassNET.MemoryScanner;

namespace ReClassNET.Controls;

public class MemoryRecordList : ListBox
{
    public ObservableCollection<MemoryRecord> Records { get; } = new();
    public MemoryRecord SelectedRecord => SelectedItem as MemoryRecord;
    public MemoryRecordList()
    {
        ItemsSource = Records;
        SelectionMode = SelectionMode.Multiple;
        ItemTemplate = new FuncDataTemplate<MemoryRecord>((record, _) =>
        {
            var row = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 12 };
            foreach (var field in new[] { nameof(record.AddressStr),nameof(record.ValueType),nameof(record.ValueStr),nameof(record.PreviousValueStr),nameof(record.Description) })
            {
                var text = new TextBlock { MinWidth = 90 };
                text.Bind(TextBlock.TextProperty,new Binding(field));
                row.Children.Add(text);
            }
            return row;
        });
    }
    public void SetRecords(IEnumerable<MemoryRecord> records)
    {
        Records.Clear();
        foreach (var record in records) Records.Add(record);
    }
    public void RefreshValues(RemoteProcess process)
    {
        foreach (var record in Records) { record.ResolveAddress(process); record.RefreshValue(process); }
    }
}
