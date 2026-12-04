using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using ReClassNET.CodeGenerator;
using ReClassNET.Logger;
using ReClassNET.Nodes;
using ReClassNET.Project;
using ReClassNET.UI;

namespace ReClassNET.Forms;

public sealed class CodeForm : Window
{
    private static readonly Dictionary<string, Dictionary<string, HighlightingBrush>> originalHighlightingColors = new();
    private readonly TextEditor editor;
    private readonly IHighlightingDefinition highlighting;

    public CodeForm(ICodeGenerator generator, IReadOnlyList<ClassNode> classes, IReadOnlyList<EnumDescription> enums, ILogger logger)
    {
        this[!TitleProperty] = UiText.Bind("{0} code", generator.Language);
        UiTheme.StyleWindow(this);
        Width = 900;
        Height = 680;
        MinWidth = 600;
        MinHeight = 400;

        var codeText = generator.GenerateCode(classes, enums, logger);
        var langName = generator.Language == Language.Cpp ? "C++" : "C#";
        highlighting = HighlightingManager.Instance.GetDefinition(langName);

        editor = new TextEditor
        {
            SyntaxHighlighting = highlighting,
            ShowLineNumbers = true,
            Text = codeText,
            IsReadOnly = true,
            FontFamily = UiTheme.GetMonoFontFamily(),
            FontSize = 13,
            Padding = new Thickness(8)
        };

        ApplyEditorTheme();
        UiTheme.ThemeChanged += ApplyEditorTheme;
        Closed += (_, _) => UiTheme.ThemeChanged -= ApplyEditorTheme;

        var lineCount = string.IsNullOrEmpty(codeText) ? 0 : codeText.Split('\n').Length;
        var linesLabel = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("{0} lines", lineCount) };
        linesLabel.Classes.Add("muted");

        var copyBtn = Dialogs.PrimaryButton("Copy code", async () =>
        {
            if (Clipboard == null) return;
            await Clipboard.SetTextAsync(editor.Text);
        });
        var copiedHint = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Copied!"), IsVisible = false, VerticalAlignment = VerticalAlignment.Center };
        UiTheme.BindResource(copiedHint, TextBlock.ForegroundProperty, "AppSuccessBrush");

        copyBtn.Click += async (_, _) =>
        {
            copiedHint.IsVisible = true;
            await Task.Delay(1500);
            copiedHint.IsVisible = false;
        };

        var saveBtn = Dialogs.Button("Save as…", async () =>
        {
            var ext = generator.Language == Language.Cpp ? ".h" : ".cs";
            if (await Dialogs.Save(this, "{0} code", ext) is { } path)
                await File.WriteAllTextAsync(path, editor.Text);
        });

        var topBar = new DockPanel();
        var right = Dialogs.RightRow(UiTheme.MakeBadge(linesLabel));
        DockPanel.SetDock(right, Dock.Right);
        topBar.Children.Add(right);
        topBar.Children.Add(Dialogs.Row(copyBtn, saveBtn, copiedHint));

        var editorBorder = new Border
        {
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            Child = editor
        };
        UiTheme.BindResource(editorBorder, Border.BorderBrushProperty, "AppBorderBrush");

        Content = Dialogs.Panel(editorBorder, topBar);
    }

    private void ApplyEditorTheme()
    {
        var dark = UiTheme.IsDarkThemeActive();
        editor.Background = new SolidColorBrush(Color.Parse(dark ? "#181A20" : "#FFFFFF"));
        editor.Foreground = new SolidColorBrush(Color.Parse(dark ? "#D4D9E4" : "#1E293B"));
        editor.LineNumbersForeground = new SolidColorBrush(Color.Parse(dark ? "#5C677B" : "#94A3B8"));

        if (highlighting == null) return;
        if (!originalHighlightingColors.TryGetValue(highlighting.Name, out var orig))
        {
            orig = new Dictionary<string, HighlightingBrush>();
            foreach (var hc in highlighting.NamedHighlightingColors)
                orig[hc.Name] = hc.Foreground;
            originalHighlightingColors[highlighting.Name] = orig;
        }

        foreach (var hc in highlighting.NamedHighlightingColors)
        {
            if (!orig.TryGetValue(hc.Name, out var baseBrush) || baseBrush == null) continue;
            if (!dark)
            {
                hc.Foreground = baseBrush;
                continue;
            }
            var c = baseBrush.GetColor(null);
            if (c is null) continue;
            var mapped = MapToDarkPalette(hc.Name, c.Value);
            hc.Foreground = new SimpleHighlightingBrush(mapped);
        }
        editor.TextArea.TextView.Redraw();
    }

    private static Color MapToDarkPalette(string name, Color original)
    {
        var n = name.ToLowerInvariant();
        if (n.Contains("comment")) return Color.Parse("#6A9955");
        if (n.Contains("string") || n.Contains("char")) return Color.Parse("#98C379");
        if (n.Contains("preprocessor") || n.Contains("directive")) return Color.Parse("#C678DD");
        if (n.Contains("keyword") || n.Contains("type") || n.Contains("visibility") || n.Contains("modifier")) return Color.Parse("#61AFEF");
        if (n.Contains("number") || n.Contains("digit")) return Color.Parse("#D19A66");
        if (n.Contains("method") || n.Contains("function")) return Color.Parse("#E5C07B");
        var lum = (0.299 * original.R + 0.587 * original.G + 0.114 * original.B) / 255.0;
        if (lum < 0.45)
        {
            var r = (byte)Math.Min(255, original.R + 120);
            var g = (byte)Math.Min(255, original.G + 120);
            var b = (byte)Math.Min(255, original.B + 120);
            return Color.FromArgb(original.A, r, g, b);
        }
        return original;
    }
}
