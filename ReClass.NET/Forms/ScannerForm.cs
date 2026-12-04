using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using ReClassNET.Controls;
using ReClassNET.DataExchange.Scanner;
using ReClassNET.Memory;
using ReClassNET.MemoryScanner;
using ReClassNET.MemoryScanner.Comparer;
using ReClassNET.UI;

namespace ReClassNET.Forms;

public partial class ScannerForm : Window
{
    private readonly RemoteProcess process;
    private Scanner scanner;
    private CancellationTokenSource cancel;
    private readonly MemoryRecordList results = new(), addresses = new();
    private readonly ComboBox type = new() { ItemTemplate = Dialogs.EnumTemplate, ItemsSource = Enum.GetValues<ScanValueType>(), SelectedItem = ScanValueType.Integer };
    private readonly ComboBox compare = new() { ItemTemplate = Dialogs.EnumTemplate }, round = new() { ItemTemplate = Dialogs.EnumTemplate, ItemsSource = Enum.GetValues<ScanRoundMode>(), SelectedItem = ScanRoundMode.Normal };
    private readonly ComboBox encodingBox = new() { ItemsSource = new[] { Encoding.UTF8,Encoding.Unicode,Encoding.UTF32 },SelectedItem = Encoding.UTF8 };
    private readonly CheckBox caseSensitive = new() { [!ContentControl.ContentProperty] = UiText.Bind("Case sensitive") }, hex = new() { [!ContentControl.ContentProperty] = UiText.Bind("Hex") };
    private readonly TextBox first = new() { Text="0", Width=130 }, second = new() { Text="0",Width=130 };
    private readonly TextBlock summary = new(); private readonly ProgressBar progress = new() { Maximum=100, Height=6 };
    private readonly ScanSettings options = ScanSettings.Default;
    private string addressFile;
    private bool closing, resetAfterScan;

    public ScannerForm(RemoteProcess process)
    {
        this.process = process; this[!Window.TitleProperty] = UiText.Bind("Memory scanner"); Width=1040; Height=720; Icon=Dialogs.AppIcon;
        var timer = new DispatcherTimer { Interval=TimeSpan.FromSeconds(1) };
        timer.Tick += (_,_) => { if (process.IsValid && cancel == null) { results.RefreshValues(process); addresses.RefreshValues(process); } };
        Opened += (_,_) => timer.Start();
        Closing += (_,e) => { if (cancel != null) { closing=true; e.Cancel=true; cancel.Cancel(); } };
        Closed += (_,_) => { timer.Stop(); process.ProcessClosing -= ProcessClosing; scanner?.Dispose(); };
        process.ProcessClosing += ProcessClosing;
        type.SelectionChanged += (_,_) => UpdateChoices();
        compare.SelectionChanged += (_,_) => second.IsVisible = compare.SelectedItem is ScanCompareType.Between or ScanCompareType.BetweenOrEqual;
        var filters = new StackPanel { Spacing=4 };
        filters.Children.Add(Dialogs.Row(type,compare,first,second,hex));
        filters.Children.Add(Dialogs.Row(round,encodingBox,caseSensitive,Dialogs.Button("Scan settings…",EditOptions)));
        filters.Children.Add(Dialogs.Row(Dialogs.Button("First scan",async () => await Scan(true)),
            Dialogs.Button("Next scan",async () => await Scan(false)),Dialogs.Button("Undo",() =>
            { if (cancel == null && scanner?.CanUndoLastScan == true) { scanner.UndoLastScan(); ShowScannerResults(scanner); } }),
            Dialogs.Button("Cancel",() => cancel?.Cancel()),Dialogs.Button("Input correlator…",() => new InputCorrelatorForm(this,process).Show(this)),summary));
        filters.Children.Add(progress);
        var tabs = new TabControl { Items = { new TabItem { [!TabItem.HeaderProperty] = UiText.Bind("Results"),Content=results },new TabItem { [!TabItem.HeaderProperty] = UiText.Bind("Address list"),Content=addresses } } };
        results.DoubleTapped += (_,_) => AddSelected();
        foreach (var list in new[] { results,addresses })
        {
            list.ContextMenu = new ContextMenu { Items = {
                MainForm.Item("Set current class address",() => { if (list.SelectedRecord is { } r) LinkedWindowFeatures.SetCurrentClassAddress(r.RealAddress); }),
                MainForm.Item("Create class",() => { if (list.SelectedRecord is { } r) LinkedWindowFeatures.CreateClassAtAddress(r.RealAddress,true); }),
                MainForm.Item("Copy address",async () => { if (list.SelectedRecord is { } r) await Clipboard.SetTextAsync(r.AddressStr); }),
                MainForm.Item("Edit value…",async () => { if (list.SelectedRecord is { } r && await Dialogs.Prompt(this,"Value",r.ValueStr) is { } v) r.SetValue(process,v,r.ShowValueHexadecimal); })
            } };
        }
        Content = Dialogs.Panel(tabs,filters,Dialogs.Row(Dialogs.Button("Add to address list",AddSelected),
            Dialogs.Button("Remove",() => { foreach (var r in addresses.SelectedItems.Cast<MemoryRecord>().ToList()) addresses.Records.Remove(r); }),
            Dialogs.Button("Open list…",async () => await AddressFile(false,false)),Dialogs.Button("Save",async () => await AddressFile(true,false)),
            Dialogs.Button("Save as…",async () => await AddressFile(true,true)),Dialogs.Button("Clear",addresses.Records.Clear)));
        UpdateChoices();
    }

    private void AddSelected()
    {
        foreach (var r in results.SelectedItems.Cast<MemoryRecord>()) if (!addresses.Records.Contains(r)) addresses.Records.Add(r);
    }
    private void ProcessClosing(RemoteProcess _)
    {
        if (cancel != null) { resetAfterScan = true; cancel.Cancel(); }
        else Reset();
    }
    private void Reset() { scanner?.Dispose(); scanner=null; results.Records.Clear(); summary.Text=""; UpdateChoices(); }
    private void UpdateChoices()
    {
        type.IsEnabled = scanner == null;
        var v = (ScanValueType)type.SelectedItem;
        var values = Enum.GetValues<ScanCompareType>().Where(c => v is ScanValueType.ArrayOfBytes or ScanValueType.String or ScanValueType.Regex ?
            c == ScanCompareType.Equal : scanner == null ? c is not (ScanCompareType.Changed or ScanCompareType.NotChanged or ScanCompareType.Decreased or ScanCompareType.DecreasedOrEqual or ScanCompareType.Increased or ScanCompareType.IncreasedOrEqual) : c != ScanCompareType.Unknown).ToArray();
        var previous = compare.SelectedItem;
        compare.ItemsSource = values;
        compare.SelectedItem = previous is ScanCompareType c && values.Contains(c) ? c : values[0];
        second.IsVisible = compare.SelectedItem is ScanCompareType.Between or ScanCompareType.BetweenOrEqual;
    }
    private async Task Scan(bool fresh, ScanSettings settings = null, IScanComparer comparer = null)
    {
        if (cancel != null || !process.IsValid || !fresh && scanner == null) return;
        cancel = new CancellationTokenSource();
        try
        {
            settings ??= fresh ? options : scanner.Settings;
            if (fresh) settings.ValueType = (ScanValueType)type.SelectedItem;
            comparer ??= CreateComparer(settings);
            if (fresh) { scanner?.Dispose(); scanner = new Scanner(process,settings); }
            await scanner.Search(comparer,new Progress<int>(v => progress.Value=v),cancel.Token);
            ShowScannerResults(scanner);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Program.Logger.Log(ex); }
        finally
        {
            cancel.Dispose(); cancel=null; progress.Value=0;
            if (resetAfterScan) { resetAfterScan=false; Reset(); } else UpdateChoices();
            if (closing) Close();
        }
    }
    public async void ExcuteScan(ScanSettings settings, IScanComparer comparer)
    {
        type.SelectedItem=settings.ValueType;
        await Scan(true,settings,comparer);
    }
    public void ShowScannerResults(Scanner source)
    {
        summary[!TextBlock.TextProperty] = UiText.Bind("Found {0:N0}", source.TotalResultCount);
        results.SetRecords(source.GetResults().Take(10000).OrderBy(r => r.Address).Select(r => new MemoryRecord(r)));
        results.RefreshValues(process);
    }

    private async void EditOptions()
    {
        if (cancel != null || scanner != null) return;
        var fields = new StackPanel { Spacing=5 };
        foreach (var p in typeof(ScanSettings).GetProperties().Where(p => p.CanWrite && p.Name != nameof(options.ValueType)))
        {
            Control input;
            if (p.PropertyType == typeof(bool))
            {
                var checkbox = new CheckBox { IsChecked=(bool)p.GetValue(options) };
                checkbox.IsCheckedChanged += (_,_) => p.SetValue(options,checkbox.IsChecked == true); input=checkbox;
            }
            else if (p.PropertyType == typeof(SettingState))
            {
                var combo = new ComboBox { ItemTemplate=Dialogs.EnumTemplate, ItemsSource=Enum.GetValues<SettingState>(),SelectedItem=p.GetValue(options) };
                combo.SelectionChanged += (_,_) => p.SetValue(options,combo.SelectedItem); input=combo;
            }
            else
            {
                var text = new TextBox { Width=190,Text=p.GetValue(options) is IntPtr n ? n.ToString("X") : p.GetValue(options).ToString() };
                text.LostFocus += (_,_) =>
                {
                    if (p.PropertyType == typeof(IntPtr) && long.TryParse(text.Text,System.Globalization.NumberStyles.HexNumber,null,out var address)) p.SetValue(options,(IntPtr)address);
                    if (p.PropertyType == typeof(int) && int.TryParse(text.Text,out var i) && i > 0) p.SetValue(options,i);
                }; input=text;
            }
            fields.Children.Add(Dialogs.Row(new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(p.Name),Width=180 },input));
        }
        await Dialogs.Window("Scan settings",490,520,new ScrollViewer { Content=fields }).ShowDialog(this);
    }

    private async Task AddressFile(bool save,bool choose)
    {
        try
        {
            if (save)
            {
                var path = addressFile;
                if (choose || path == null) path=await Dialogs.Save(this,"Address list",ReClassScanFile.FileExtension);
                if (path != null) { new ReClassScanFile().Save(addresses.Records,path,Program.Logger); addressFile=path; }
                return;
            }
            var file=await Dialogs.Open(this,"Address lists","*"+ReClassScanFile.FileExtension,"*"+CheatEngineFile.FileExtension,"*"+CrySearchFile.FileExtension);
            if (file == null) return;
            IScannerImport reader=Path.GetExtension(file).ToLowerInvariant() switch {
                CheatEngineFile.FileExtension => new CheatEngineFile(), CrySearchFile.FileExtension => new CrySearchFile(), _ => new ReClassScanFile() };
            addresses.SetRecords(reader.Load(file,Program.Logger)); addresses.RefreshValues(process);
            addressFile=reader is ReClassScanFile ? file : null;
        }
        catch (Exception ex) { Program.Logger.Log(ex); }
    }
}
