using System.Collections.Generic;
using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Layout;
using Avalonia.Media;
using ReClassNET.Memory;
using ReClassNET.MemoryScanner;
using ReClassNET.UI;

namespace ReClassNET.Controls;

public class MemoryRecordList : ListBox
{
    public ObservableCollection<MemoryRecord> Records { get; } = new();
    public MemoryRecord SelectedRecord => SelectedItem as MemoryRecord;

    public MemoryRecordList()
    {
        ItemsSource = Records;
        SelectionMode = SelectionMode.Multiple;
        var mono = UiTheme.GetMonoFontFamily();
        ItemTemplate = new FuncDataTemplate<MemoryRecord>((record, _) =>
        {
            if (record == null) return null;
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("150,120,150,150,*")
            };

            var addr = new TextBlock
            {
                FontFamily = mono,
                VerticalAlignment = VerticalAlignment.Center,
                [!TextBlock.TextProperty] = new Binding(nameof(record.AddressStr))
            };
            UiTheme.BindResource(addr, TextBlock.ForegroundProperty, "AppSuccessBrush");

            var type = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                [!TextBlock.TextProperty] = UiText.Bind(record.ValueType.ToString())
            };

            var val = new TextBlock
            {
                FontFamily = mono,
                VerticalAlignment = VerticalAlignment.Center,
                [!TextBlock.TextProperty] = new Binding(nameof(record.ValueStr)),
                [!TextBlock.ForegroundProperty] = new Binding(nameof(record.HasChangedValue))
                {
                    Converter = new FuncValueConverter<bool, IBrush>(changed =>
                    {
                        if (changed && Application.Current != null && Application.Current.TryFindResource("AppWarningBrush", Application.Current.ActualThemeVariant, out var res) && res is IBrush b)
                            return b;
                        if (Application.Current != null && Application.Current.TryFindResource("AppTextPrimary", Application.Current.ActualThemeVariant, out var prim) && prim is IBrush pb)
                            return pb;
                        return null;
                    })
                }
            };

            var prev = new TextBlock
            {
                FontFamily = mono,
                VerticalAlignment = VerticalAlignment.Center,
                [!TextBlock.TextProperty] = new Binding(nameof(record.PreviousValueStr))
            };
            prev.Classes.Add("muted");

            var desc = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                [!TextBlock.TextProperty] = new Binding(nameof(record.Description))
            };

            Grid.SetColumn(addr, 0);
            Grid.SetColumn(type, 1);
            Grid.SetColumn(val, 2);
            Grid.SetColumn(prev, 3);
            Grid.SetColumn(desc, 4);

            grid.Children.Add(addr);
            grid.Children.Add(type);
            grid.Children.Add(val);
            grid.Children.Add(prev);
            grid.Children.Add(desc);
            return grid;
        });
    }

    public static Control CreateHeader()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("150,120,150,150,*") };
        void AddCol(int col, string key)
        {
            var tb = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(key), FontWeight = FontWeight.SemiBold, FontSize = 12 };
            tb.Classes.Add("muted");
            Grid.SetColumn(tb, col);
            grid.Children.Add(tb);
        }
        AddCol(0, "Address");
        AddCol(1, "Type");
        AddCol(2, "Value");
        AddCol(3, "Previous");
        AddCol(4, "Description");
        return new Border { Classes = { "table-header" }, Child = grid };
    }

    public void SetRecords(IEnumerable<MemoryRecord> records)
    {
        Records.Clear();
        foreach (var record in records) Records.Add(record);
    }

    public void RefreshValues(RemoteProcess process)
    {
        foreach (var record in Records)
        {
            record.ResolveAddress(process);
            record.RefreshValue(process);
        }
    }
}
