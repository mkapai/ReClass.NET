using System;
using Avalonia.Controls;
using Avalonia.Threading;
using ReClassNET.Forms;

namespace ReClassNET.Logger;

public sealed class GuiLogger : BaseLogger
{
    private Window window;
    private readonly ListBox entries = new();
    public LogLevel Level { get; set; } = LogLevel.Warning;
    public GuiLogger() => NewLogEntry += (level, text, error) =>
    {
        if (level < Level) return;
        Dispatcher.UIThread.Post(() =>
        {
            entries.Items.Add($"{DateTime.Now:T}  {UiText.Get(level.ToString())}  {text}");
            ShowForm();
        });
    };

    public void ShowForm()
    {
        if (window == null)
        {
            window = Dialogs.Window("Log", 760, 340, Dialogs.Panel(entries, bottom: Dialogs.Button("Clear", entries.Items.Clear)));
            window.Closed += (_, _) => { ((DockPanel)window.Content).Children.Remove(entries); window = null; };
        }
        window.Show();
        window.Activate();
    }
}
