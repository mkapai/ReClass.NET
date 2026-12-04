using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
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
    private readonly ComboBox type = new() { ItemTemplate = Dialogs.EnumTemplate, ItemsSource = Enum.GetValues<ScanValueType>(), SelectedItem = ScanValueType.Integer, MinWidth = 140 };
    private readonly ComboBox compare = new() { ItemTemplate = Dialogs.EnumTemplate, MinWidth = 175 };
    private readonly ComboBox round = new() { ItemTemplate = Dialogs.EnumTemplate, ItemsSource = Enum.GetValues<ScanRoundMode>(), SelectedItem = ScanRoundMode.Normal, MinWidth = 110 };
    private readonly ComboBox encodingBox = new()
    {
        ItemsSource = new[] { Encoding.UTF8, Encoding.Unicode, Encoding.UTF32 },
        SelectedItem = Encoding.UTF8,
        MinWidth = 110,
        ItemTemplate = new FuncDataTemplate<Encoding>((e, _) => new TextBlock
        {
            Text = e == null ? null : e.CodePage == 65001 ? "UTF-8" : e.CodePage == 1200 ? "UTF-16" : e.CodePage == 12000 ? "UTF-32" : e.WebName
        })
    };
    private readonly CheckBox caseSensitive = new() { [!ContentControl.ContentProperty] = UiText.Bind("Case sensitive") };
    private readonly CheckBox hex = new() { [!ContentControl.ContentProperty] = UiText.Bind("Hex") };
    private readonly TextBox first = new() { Text = "0", Width = 145, FontFamily = UiTheme.GetMonoFontFamily() };
    private readonly TextBox second = new() { Text = "0", Width = 145, FontFamily = UiTheme.GetMonoFontFamily() };
    private readonly TextBlock summary = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly ProgressBar progress = new() { Maximum = 100, Height = 5 };
    private readonly ScanSettings options = ScanSettings.Default;
    private readonly Button firstScanButton, nextScanButton, newScanButton, undoButton, cancelButton, settingsButton;
    private readonly TextBlock roundLabel, encodingLabel;
    private string addressFile;
    private bool closing, resetAfterScan;

    public ScannerForm(RemoteProcess process)
    {
        this.process = process;
        this[!Window.TitleProperty] = UiText.Bind("Memory scanner");
        UiTheme.StyleWindow(this);
        Width = 1080;
        Height = 740;
        MinWidth = 760;
        MinHeight = 500;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => { if (process.IsValid && cancel == null) { results.RefreshValues(process); addresses.RefreshValues(process); } };
        Opened += (_, _) => timer.Start();
        Closing += (_, e) => { if (cancel != null) { closing = true; e.Cancel = true; cancel.Cancel(); } };
        Closed += (_, _) => { timer.Stop(); process.ProcessClosing -= ProcessClosing; scanner?.Dispose(); };
        process.ProcessClosing += ProcessClosing;

        type.SelectionChanged += (_, _) => UpdateChoices();
        compare.SelectionChanged += (_, _) => UpdateInputVisibility();

        firstScanButton = Dialogs.PrimaryButton("First scan", async () => await Scan(true));
        nextScanButton = Dialogs.Button("Next scan", async () => await Scan(false));
        newScanButton = Dialogs.Button("New scan", Reset);
        undoButton = Dialogs.Button("Undo", () =>
        {
            if (cancel == null && scanner?.CanUndoLastScan == true)
            {
                scanner.UndoLastScan();
                ShowScannerResults(scanner);
                UpdateChoices();
            }
        });
        cancelButton = Dialogs.Button("Cancel", () => cancel?.Cancel());
        settingsButton = Dialogs.Button("Scan settings…", EditOptions);

        roundLabel = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Round mode"), VerticalAlignment = VerticalAlignment.Center };
        roundLabel.Classes.Add("muted");
        encodingLabel = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Encoding"), VerticalAlignment = VerticalAlignment.Center };
        encodingLabel.Classes.Add("muted");

        summary.Classes.Add("muted");

        var controlsCard = new Border
        {
            Classes = { "card" },
            Child = new StackPanel
            {
                Spacing = 10,
                Children =
                {
                    Dialogs.Row(type, compare, first, second, hex),
                    Dialogs.Row(roundLabel, round, encodingLabel, encodingBox, caseSensitive, settingsButton,
                        Dialogs.Button("Input correlator…", () => new InputCorrelatorForm(this, process).Show(this))),
                    new DockPanel
                    {
                        Children =
                        {
                            summary,
                            Dialogs.Row(firstScanButton, nextScanButton, newScanButton, undoButton, cancelButton)
                        }
                    },
                    progress
                }
            }
        };
        DockPanel.SetDock(summary, Dock.Right);

        var resultsTab = new DockPanel();
        var resultsHeader = MemoryRecordList.CreateHeader();
        DockPanel.SetDock(resultsHeader, Dock.Top);
        resultsTab.Children.Add(resultsHeader);
        resultsTab.Children.Add(results);

        var addressesTab = new DockPanel();
        var addressesHeader = MemoryRecordList.CreateHeader();
        DockPanel.SetDock(addressesHeader, Dock.Top);
        addressesTab.Children.Add(addressesHeader);
        addressesTab.Children.Add(addresses);

        var tabs = new TabControl
        {
            Items =
            {
                new TabItem { [!TabItem.HeaderProperty] = UiText.Bind("Results"), Content = resultsTab },
                new TabItem { [!TabItem.HeaderProperty] = UiText.Bind("Address list"), Content = addressesTab }
            }
        };
        var tabBorder = new Border
        {
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            Child = tabs
        };
        UiTheme.BindResource(tabBorder, Border.BorderBrushProperty, "AppBorderBrush");

        results.DoubleTapped += (_, _) => AddSelected();
        foreach (var list in new[] { results, addresses })
        {
            list.ContextMenu = new ContextMenu
            {
                Items =
                {
                    MainForm.Item("Set current class address", () => { if (list.SelectedRecord is { } r) LinkedWindowFeatures.SetCurrentClassAddress(r.RealAddress); }),
                    MainForm.Item("Create class", () => { if (list.SelectedRecord is { } r) LinkedWindowFeatures.CreateClassAtAddress(r.RealAddress, true); }),
                    MainForm.Item("Copy address", async () => { if (list.SelectedRecord is { } r && Clipboard != null) await Clipboard.SetTextAsync(r.AddressStr); }),
                    MainForm.Item("Edit value…", async () => { if (list.SelectedRecord is { } r && await Dialogs.Prompt(this, "Value", r.ValueStr) is { } v) r.SetValue(process, v, r.ShowValueHexadecimal); })
                }
            };
        }

        var bottomBar = new DockPanel();
        var rightButtons = Dialogs.RightRow(
            Dialogs.Button("Open list…", async () => await AddressFile(false, false)),
            Dialogs.Button("Save", async () => await AddressFile(true, false)),
            Dialogs.Button("Save as…", async () => await AddressFile(true, true)),
            Dialogs.Button("Clear", addresses.Records.Clear));
        DockPanel.SetDock(rightButtons, Dock.Right);
        bottomBar.Children.Add(rightButtons);
        bottomBar.Children.Add(Dialogs.Row(
            Dialogs.PrimaryButton("Add to address list", AddSelected),
            Dialogs.Button("Remove", () => { foreach (var r in addresses.SelectedItems.Cast<MemoryRecord>().ToList()) addresses.Records.Remove(r); })));

        Content = Dialogs.Panel(tabBorder, controlsCard, bottomBar);
        UpdateChoices();
    }

    private void AddSelected()
    {
        foreach (var r in results.SelectedItems.Cast<MemoryRecord>())
            if (!addresses.Records.Contains(r)) addresses.Records.Add(r);
    }

    private void ProcessClosing(RemoteProcess _)
    {
        if (cancel != null) { resetAfterScan = true; cancel.Cancel(); }
        else Reset();
    }

    private void Reset()
    {
        if (cancel != null) return;
        scanner?.Dispose();
        scanner = null;
        results.Records.Clear();
        summary.ClearValue(TextBlock.TextProperty);
        summary.Text = "";
        UpdateChoices();
    }

    private void UpdateInputVisibility()
    {
        var v = (ScanValueType)type.SelectedItem;
        var c = compare.SelectedItem is ScanCompareType ct ? ct : ScanCompareType.Equal;
        var isRange = c is ScanCompareType.Between or ScanCompareType.BetweenOrEqual;
        var needsNoValue = c is ScanCompareType.Unknown or ScanCompareType.Changed or ScanCompareType.NotChanged
            or ScanCompareType.Increased or ScanCompareType.IncreasedOrEqual or ScanCompareType.Decreased or ScanCompareType.DecreasedOrEqual;
        var isInt = v is ScanValueType.Byte or ScanValueType.Short or ScanValueType.Integer or ScanValueType.Long;
        var isFloat = v is ScanValueType.Float or ScanValueType.Double;
        var isText = v is ScanValueType.String or ScanValueType.Regex;

        first.IsVisible = !needsNoValue;
        second.IsVisible = isRange;
        hex.IsVisible = isInt && !needsNoValue;
        roundLabel.IsVisible = round.IsVisible = isFloat;
        encodingLabel.IsVisible = encodingBox.IsVisible = caseSensitive.IsVisible = isText;
    }

    private void UpdateChoices()
    {
        var scanning = cancel != null;
        var hasScanner = scanner != null;

        type.IsEnabled = !hasScanner && !scanning;
        settingsButton.IsEnabled = !hasScanner && !scanning;
        firstScanButton.IsEnabled = !scanning && !hasScanner;
        nextScanButton.IsEnabled = !scanning && hasScanner;
        newScanButton.IsEnabled = !scanning && hasScanner;
        undoButton.IsEnabled = !scanning && scanner?.CanUndoLastScan == true;
        cancelButton.IsEnabled = scanning;

        var v = (ScanValueType)type.SelectedItem;
        var values = Enum.GetValues<ScanCompareType>().Where(c => v is ScanValueType.ArrayOfBytes or ScanValueType.String or ScanValueType.Regex
            ? c == ScanCompareType.Equal
            : !hasScanner
                ? c is not (ScanCompareType.Changed or ScanCompareType.NotChanged or ScanCompareType.Decreased or ScanCompareType.DecreasedOrEqual or ScanCompareType.Increased or ScanCompareType.IncreasedOrEqual)
                : c != ScanCompareType.Unknown).ToArray();
        var previous = compare.SelectedItem;
        compare.ItemsSource = values;
        compare.SelectedItem = previous is ScanCompareType prev && values.Contains(prev) ? prev : values[0];
        UpdateInputVisibility();
    }

    private async Task Scan(bool fresh, ScanSettings settings = null, IScanComparer comparer = null)
    {
        if (cancel != null || !process.IsValid || !fresh && scanner == null) return;
        cancel = new CancellationTokenSource();
        UpdateChoices();
        try
        {
            settings ??= fresh ? options : scanner.Settings;
            if (fresh) settings.ValueType = (ScanValueType)type.SelectedItem;
            comparer ??= CreateComparer(settings);
            if (fresh) { scanner?.Dispose(); scanner = new Scanner(process, settings); }
            await scanner.Search(comparer, new Progress<int>(v => progress.Value = v), cancel.Token);
            ShowScannerResults(scanner);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Program.Logger.Log(ex); }
        finally
        {
            cancel.Dispose();
            cancel = null;
            progress.Value = 0;
            if (resetAfterScan) { resetAfterScan = false; Reset(); }
            else UpdateChoices();
            if (closing) Close();
        }
    }

    public async void ExcuteScan(ScanSettings settings, IScanComparer comparer)
    {
        type.SelectedItem = settings.ValueType;
        await Scan(true, settings, comparer);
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
        var fields = new StackPanel { Spacing = 8 };
        foreach (var p in typeof(ScanSettings).GetProperties().Where(p => p.CanWrite && p.Name != nameof(options.ValueType)))
        {
            Control input;
            if (p.PropertyType == typeof(bool))
            {
                var checkbox = new CheckBox { IsChecked = (bool)p.GetValue(options) };
                checkbox.IsCheckedChanged += (_, _) => p.SetValue(options, checkbox.IsChecked == true);
                input = checkbox;
            }
            else if (p.PropertyType == typeof(SettingState))
            {
                var combo = new ComboBox { ItemTemplate = Dialogs.EnumTemplate, ItemsSource = Enum.GetValues<SettingState>(), SelectedItem = p.GetValue(options), MinWidth = 190 };
                combo.SelectionChanged += (_, _) => p.SetValue(options, combo.SelectedItem);
                input = combo;
            }
            else
            {
                var text = new TextBox
                {
                    Width = 190,
                    FontFamily = UiTheme.GetMonoFontFamily(),
                    Text = p.GetValue(options) is IntPtr n ? n.ToString("X") : p.GetValue(options).ToString()
                };
                text.TextChanged += (_, _) =>
                {
                    if (p.PropertyType == typeof(IntPtr) && long.TryParse(text.Text, System.Globalization.NumberStyles.HexNumber, null, out var address))
                        p.SetValue(options, (IntPtr)address);
                    if (p.PropertyType == typeof(int) && int.TryParse(text.Text, out var i) && i > 0)
                        p.SetValue(options, i);
                };
                input = text;
            }
            fields.Children.Add(Dialogs.Row(new TextBlock { [!TextBlock.TextProperty] = UiText.Bind(p.Name), Width = 195, VerticalAlignment = VerticalAlignment.Center }, input));
        }

        var card = new Border { Classes = { "card" }, Child = new ScrollViewer { Content = fields } };
        var win = Dialogs.Window("Scan settings", 500, 560, null);
        var close = Dialogs.PrimaryButton("Close", win.Close);
        close.IsCancel = true;
        win.Content = Dialogs.Panel(card, bottom: Dialogs.RightRow(close));
        await win.ShowDialog(this);
    }

    private async Task AddressFile(bool save, bool choose)
    {
        try
        {
            if (save)
            {
                var path = addressFile;
                if (choose || path == null) path = await Dialogs.Save(this, "Address list", ReClassScanFile.FileExtension);
                if (path != null) { new ReClassScanFile().Save(addresses.Records, path, Program.Logger); addressFile = path; }
                return;
            }
            var file = await Dialogs.Open(this, "Address lists", "*" + ReClassScanFile.FileExtension, "*" + CheatEngineFile.FileExtension, "*" + CrySearchFile.FileExtension);
            if (file == null) return;
            IScannerImport reader = Path.GetExtension(file).ToLowerInvariant() switch
            {
                CheatEngineFile.FileExtension => new CheatEngineFile(),
                CrySearchFile.FileExtension => new CrySearchFile(),
                _ => new ReClassScanFile()
            };
            addresses.SetRecords(reader.Load(file, Program.Logger));
            addresses.RefreshValues(process);
            addressFile = reader is ReClassScanFile ? file : null;
        }
        catch (Exception ex) { Program.Logger.Log(ex); }
    }
}
