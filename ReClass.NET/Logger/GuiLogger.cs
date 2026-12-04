using System;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Avalonia.Threading;
using ReClassNET.Forms;
using ReClassNET.UI;

namespace ReClassNET.Logger;

public sealed class GuiLogger : BaseLogger
{
    private sealed record LogRecord(DateTime Time, LogLevel Level, string Text);

    private Window window;
    private readonly ObservableCollection<LogRecord> records = new();
    private readonly ListBox entries = new();

    public LogLevel Level { get; set; } = LogLevel.Warning;

    public GuiLogger()
    {
        var mono = UiTheme.GetMonoFontFamily();
        entries.ItemsSource = records;
        entries.ItemTemplate = new FuncDataTemplate<LogRecord>((r, _) =>
        {
            if (r == null) return null;
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("80,90,*") };
            var time = new TextBlock { Text = $"{r.Time:T}", FontFamily = mono };
            time.Classes.Add("muted");
            var lvl = new TextBlock
            {
                [!TextBlock.TextProperty] = UiText.Bind(r.Level.ToString()),
                FontWeight = FontWeight.SemiBold
            };
            var resKey = r.Level switch
            {
                LogLevel.Error => "AppDangerBrush",
                LogLevel.Warning => "AppWarningBrush",
                LogLevel.Information => "AppAccentBrush",
                _ => "AppTextMuted"
            };
            UiTheme.BindResource(lvl, TextBlock.ForegroundProperty, resKey);
            var msg = new TextBlock { Text = r.Text, TextWrapping = TextWrapping.Wrap };
            Grid.SetColumn(time, 0);
            Grid.SetColumn(lvl, 1);
            Grid.SetColumn(msg, 2);
            grid.Children.Add(time);
            grid.Children.Add(lvl);
            grid.Children.Add(msg);
            return grid;
        });

        NewLogEntry += (level, text, error) =>
        {
            if (level < Level) return;
            Dispatcher.UIThread.Post(() =>
            {
                records.Add(new LogRecord(DateTime.Now, level, text));
                ShowForm();
            });
        };
    }

    public void ShowForm()
    {
        if (window == null)
        {
            var border = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                ClipToBounds = true,
                Child = entries
            };
            UiTheme.BindResource(border, Border.BorderBrushProperty, "AppBorderBrush");

            var copy = Dialogs.Button("Copy all", async () =>
            {
                if (window?.Clipboard == null) return;
                var all = string.Join(Environment.NewLine, records.Select(r => $"{r.Time:T}  {UiText.Get(r.Level.ToString())}  {r.Text}"));
                await window.Clipboard.SetTextAsync(all);
            });
            var clear = Dialogs.Button("Clear", records.Clear);

            window = Dialogs.Window("Log", 780, 360, null);
            var close = Dialogs.PrimaryButton("Close", window.Close);
            close.IsCancel = true;

            var bottom = new DockPanel();
            var right = Dialogs.RightRow(close);
            DockPanel.SetDock(right, Dock.Right);
            bottom.Children.Add(right);
            bottom.Children.Add(Dialogs.Row(copy, clear));

            window.Content = Dialogs.Panel(border, bottom: bottom);
            window.Closed += (_, _) =>
            {
                border.Child = null;
                window = null;
            };
        }
        window.Show();
        window.Activate();
    }
}
