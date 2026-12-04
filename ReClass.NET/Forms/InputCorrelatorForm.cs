using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using ReClassNET.Input;
using ReClassNET.Memory;
using ReClassNET.MemoryScanner;

namespace ReClassNET.Forms;

public sealed class InputCorrelatorForm : Window
{
    private readonly KeyboardInput input = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private readonly ListBox hotkeys = new();
    private readonly TextBox capture = new() { IsReadOnly=true,[!TextBox.WatermarkProperty] = UiText.Bind("Focus here and press a key combination"),Width=320 };
    private KeyboardHotkey captured = new();
    private readonly TextBlock info = new();
    private readonly ComboBox type = new() { ItemTemplate = Dialogs.EnumTemplate, ItemsSource = new[] { ScanValueType.Byte,ScanValueType.Short,ScanValueType.Integer,ScanValueType.Long,ScanValueType.Float,ScanValueType.Double },SelectedItem=ScanValueType.Integer };
    private readonly CancellationTokenSource lifetime = new();
    private InputCorrelatedScanner scanner;
    private Task operation = Task.CompletedTask;
    private DateTime nextRefine;
    private bool stopping;

    public InputCorrelatorForm(ScannerForm parent, RemoteProcess process)
    {
        this[!Window.TitleProperty] = UiText.Bind("Input correlator"); Width=660; Height=400; Icon=Dialogs.AppIcon;
        var toggle = new Button { [!ContentControl.ContentProperty] = UiText.Bind("Start scan") };
        toggle.Click += async (_,_) =>
        {
            if (scanner == null && hotkeys.Items.Count == 0) { info[!TextBlock.TextProperty] = UiText.Bind("Add at least one hotkey."); return; }
            toggle.IsEnabled=false;
            try
            {
                if (scanner == null)
                {
                    scanner = new InputCorrelatedScanner(process,input,hotkeys.Items.Cast<KeyboardHotkey>().ToList(),(ScanValueType)type.SelectedItem);
                    operation=scanner.Initialize(); await operation; toggle[!ContentControl.ContentProperty] = UiText.Bind("Stop scan");
                }
                else
                {
                    stopping=true; await operation;
                    parent.ShowScannerResults(scanner); scanner.Dispose(); scanner=null; toggle[!ContentControl.ContentProperty] = UiText.Bind("Start scan");
                }
            }
            catch (Exception ex) { scanner?.Dispose(); scanner=null; Program.Logger.Log(ex); }
            finally { stopping=false; toggle.IsEnabled=true; }
        };
        timer.Tick += async (_,_) =>
        {
            if (scanner == null)
            {
                if (!capture.IsFocused) return;
                var keys=input.GetPressedKeys();
                if (keys.Length == 0) return;
                captured=new KeyboardHotkey(); foreach (var key in keys) captured.AddKey(key); capture.Text=captured.ToString();
            }
            else if (!stopping && operation.IsCompletedSuccessfully)
            {
                scanner.CorrelateInput();
                if (DateTime.UtcNow < nextRefine) return;
                nextRefine=DateTime.UtcNow.AddMilliseconds(400);
                try
                {
                    operation=scanner.RefineResults(lifetime.Token,null); await operation;
                    if (scanner != null) info[!TextBlock.TextProperty] = UiText.Bind("Scans {0}    Possible values {1}", scanner.ScanCount, scanner.TotalResultCount);
                }
                catch (OperationCanceledException) { }
                catch (Exception ex) { Program.Logger.Log(ex); }
            }
        };
        Content=Dialogs.Panel(hotkeys,Dialogs.Row(capture,Dialogs.Button("Add",() =>
        { if (!captured.IsEmpty) { hotkeys.Items.Add(captured); captured=new KeyboardHotkey(); capture.Text=""; } }),
            Dialogs.Button("Remove",() => { if (hotkeys.SelectedIndex >= 0) hotkeys.Items.RemoveAt(hotkeys.SelectedIndex); })),
            Dialogs.Row(type,toggle,info));
        Opened += (_,_) => timer.Start();
        Closing += async (_,e) =>
        {
            timer.Stop(); stopping=true; lifetime.Cancel();
            if (operation.IsCompleted) return;
            e.Cancel=true; try { await operation; } catch (Exception) { } Close();
        };
        Closed += (_,_) => { scanner?.Dispose(); scanner=null; input.Dispose(); lifetime.Dispose(); };
    }
}
