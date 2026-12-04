using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using ReClassNET;
using ReClassNET.DataExchange.ReClass;
using ReClassNET.Native;
using ReClassNET.Util;

namespace ReClassNET_Launcher;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var options = new CommandLineArgs(args);
        if (options[Constants.CommandLineOptions.FileExtRegister] != null ||
            options[Constants.CommandLineOptions.FileExtUnregister] != null)
        {
            if (!OperatingSystem.IsWindows()) return 1;

            if (options[Constants.CommandLineOptions.FileExtRegister] != null)
                return WindowsFileAssociation.RegisterExtension(ReClassNetFile.FileExtension, ReClassNetFile.FileExtensionId,
                    Environment.ProcessPath, Constants.ApplicationName) ? 0 : 1;

            WindowsFileAssociation.UnregisterExtension(ReClassNetFile.FileExtension, ReClassNetFile.FileExtensionId);
            return 0;
        }

        var executable = OperatingSystem.IsWindows() ? "ReClass.NET.exe" : "ReClass.NET";
        var path = Path.Combine(AppContext.BaseDirectory, "x64", executable);
        try
        {
            var start = new ProcessStartInfo(path) { UseShellExecute = false };
            foreach (var arg in args) start.ArgumentList.Add(arg);
            using var editor = Process.Start(start);
            return 0;
        }
        catch (Exception ex) when (ex is Win32Exception or IOException)
        {
            LauncherError.Message = $"Could not start {path}{Environment.NewLine}{ex.Message}";
            Console.Error.WriteLine(LauncherError.Message);
            AppBuilder.Configure<LauncherError>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
            return 1;
        }
    }
}

internal sealed class LauncherError : Application
{
    internal static string Message { get; set; }
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var close = new Button { Content = "Close", HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
            var window = new Window
            {
                Title = Constants.ApplicationName,
                Width = 480,
                SizeToContent = SizeToContent.Height,
                Content = new StackPanel
                {
                    Margin = new Thickness(20), Spacing = 16,
                    Children = { new TextBlock { Text = Message, TextWrapping = TextWrapping.Wrap }, close }
                }
            };
            close.Click += (_, _) => window.Close();
            desktop.MainWindow = window;
        }
        base.OnFrameworkInitializationCompleted();
    }
}
