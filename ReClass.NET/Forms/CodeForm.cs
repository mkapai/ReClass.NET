using System.Collections.Generic;
using Avalonia.Controls;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using ReClassNET.CodeGenerator;
using ReClassNET.Logger;
using ReClassNET.Nodes;
using ReClassNET.Project;

namespace ReClassNET.Forms;

public sealed class CodeForm : Window
{
    public CodeForm(ICodeGenerator generator, IReadOnlyList<ClassNode> classes, IReadOnlyList<EnumDescription> enums, ILogger logger)
    {
        this[!TitleProperty] = UiText.Bind("{0} code", generator.Language);
        Icon = Dialogs.AppIcon;
        Width = 820; Height = 640;
        Content = new TextEditor { SyntaxHighlighting = HighlightingManager.Instance.GetDefinition(generator.Language == Language.Cpp ? "C++" : "C#"), ShowLineNumbers = true,
            Text = generator.GenerateCode(classes, enums, logger), IsReadOnly = true,
            FontFamily = Program.MonoSpaceFont.Font.FontFamily };
    }
}
