using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Interactivity;
using Avalonia.Themes.Fluent;
using ReClassNET.Core;
using ReClassNET.Forms;
using ReClassNET.Logger;
using ReClassNET.Memory;
using ReClassNET.Native;
using ReClassNET.UI;
using ReClassNET.Util;

namespace ReClassNET;

public static class Program
{
    public static CommandLineArgs CommandLineArgs { get; private set; }
    public static Settings Settings { get; private set; }
    public static ILogger Logger { get; private set; }
    public static Random GlobalRandom => Random.Shared;
    public static RemoteProcess RemoteProcess { get; private set; }
    public static CoreFunctionsManager CoreFunctions => RemoteProcess.CoreFunctions;
    public static MainForm MainForm { get; private set; }
    public static FontEx MonoSpaceFont { get; private set; }

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void RegisterEncodings() => System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

    [STAThread]
    private static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CommandLineArgs = new CommandLineArgs(args);
        Settings = SettingsSerializer.Load();
        UiText.Instance.Reload(Settings.InterfaceLanguage);
        if (OperatingSystem.IsWindows() && Settings.RunAsAdmin && !WinUtil.IsAdministrator)
        {
            var start = new ProcessStartInfo(Environment.ProcessPath) { UseShellExecute = true, Verb = "runas" };
            foreach (var arg in args) start.ArgumentList.Add(arg);
            try { Process.Start(start); }
            catch (System.ComponentModel.Win32Exception) { return 1; }
            return 0;
        }
        return AppBuilder.Configure<DesktopApplication>().UsePlatformDetect().StartWithClassicDesktopLifetime(args, ShutdownMode.OnMainWindowClose);
    }

    public sealed class DesktopApplication : Application
    {
        public override void Initialize()
        {
            Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) => GlobalWindowManager.AddWindow(window));
            Window.WindowClosedEvent.AddClassHandler<Window>((window, _) => GlobalWindowManager.RemoveWindow(window));
            Styles.Add(UiTheme.CreateFluentTheme());
            UiTheme.RegisterResources(Resources);
            Styles.Add(UiTheme.CreateAppStyles());
            Styles.Add(new Avalonia.Markup.Xaml.Styling.StyleInclude(new Uri("avares://ReClass.NET/"))
            {
                Source = new Uri("avares://AvaloniaEdit/Themes/Fluent/AvaloniaEdit.xaml")
            });
            UiTheme.ApplyTheme(Settings?.AppTheme ?? "Dark", Settings, syncCanvasIfPreset: true);
            ActualThemeVariantChanged += (_, _) =>
            {
                if (string.Equals(Settings?.AppTheme, "System", StringComparison.OrdinalIgnoreCase))
                {
                    UiTheme.ApplyTheme("System", Settings, syncCanvasIfPreset: true);
                }
            };
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                try
                {
                    NativeMethods.EnableDebugPrivileges();
                    var face = new Typeface(OperatingSystem.IsWindows()
                        ? "Cascadia Mono, Consolas, Courier New, monospace"
                        : "JetBrains Mono, DejaVu Sans Mono, monospace");
                    var cell = new FormattedText("0", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, 13, Brushes.Black);
                    MonoSpaceFont = new FontEx { Font = face, Width = (int)Math.Ceiling(cell.Width), Height = Math.Max(20, (int)Math.Ceiling(cell.Height) + 4) };
                    Logger = new GuiLogger();
                    RemoteProcess = new RemoteProcess(new CoreFunctionsManager());
                    desktop.MainWindow = MainForm = new MainForm();
                    desktop.Exit += (_, _) =>
                    {
                        var core = CoreFunctions;
                        RemoteProcess.Dispose();
                        core.Dispose();
                        SettingsSerializer.Save(Settings);
                    };
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine(ex);
                    desktop.MainWindow = Dialogs.ErrorWindow(ex);
                }
            }
            base.OnFrameworkInitializationCompleted();
        }
    }

    public static void ShowException(Exception ex) => Avalonia.Threading.Dispatcher.UIThread.Post(() => Dialogs.ErrorWindow(ex).Show());
}
