using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ReClassNET.CodeGenerator;
using ReClassNET.Controls;
using ReClassNET.Core;
using ReClassNET.DataExchange.ReClass;
using ReClassNET.Logger;
using ReClassNET.Memory;
using ReClassNET.Nodes;
using ReClassNET.Plugins;
using ReClassNET.Project;
using ReClassNET.UI;
using ReClassNET.Util.Conversion;

namespace ReClassNET.Forms;

public partial class MainForm : Window
{
    private readonly WrapPanel toolbar = new();
    private readonly ProjectView projectView = new();
    private readonly MemoryViewControl memoryViewControl = new();
    private readonly TextBlock status = new();
    private readonly TextBlock processLabel = new() { [!TextBlock.TextProperty] = UiText.Bind("No process selected") };
    private readonly PluginManager pluginManager;
    private readonly DispatcherTimer refresh = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private Task updateProcessInformationsTask, loadSymbolsTask;
    private CancellationTokenSource loadSymbolsTaskToken;
    private ReClassNetProject currentProject;
    public ReClassNetProject CurrentProject => currentProject;
    public ProjectView ProjectView => projectView;
    public Menu MainMenu { get; } = new();
    public ClassNode CurrentClassNode
    {
        get => memoryViewControl.Node;
        set { if (memoryViewControl.Node == value) return; memoryViewControl.Node = value; projectView.SelectedClass = value; }
    }

    public MainForm()
    {
        Title = WindowTitle();
        Icon = Dialogs.AppIcon; Width = 1100; Height = 720; MinWidth = 620; MinHeight = 360;
        Topmost = Program.Settings.StayOnTop;
        pluginManager = new PluginManager(new DefaultPluginHost(this, Program.RemoteProcess, Program.Logger));
        projectView.ClassSelected += n => CurrentClassNode = n;
        var split = new Grid { ColumnDefinitions = new ColumnDefinitions("220,4,*") };
        var divider = new GridSplitter { ResizeDirection = GridResizeDirection.Columns };
        var scroll = new ScrollViewer { Content = memoryViewControl, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
        scroll.ScrollChanged += (_, _) => memoryViewControl.InvalidateVisual();
        Grid.SetColumn(divider, 1); Grid.SetColumn(scroll, 2);
        split.Children.Add(projectView); split.Children.Add(divider); split.Children.Add(scroll);
        var header = new StackPanel { Children = { MainMenu, toolbar } };
        Content = Dialogs.Panel(split, header, Dialogs.Row(processLabel, status));
        DragDrop.SetAllowDrop(this,true);
        AddHandler(DragDrop.DragOverEvent, (_,e) =>
        {
            e.DragEffects = e.DataTransfer.TryGetFiles()?.Any(f => IsProject(f.Path.LocalPath)) == true ? DragDropEffects.Copy : DragDropEffects.None;
        });
        AddHandler(DragDrop.DropEvent, (_,e) =>
        {
            var path=e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).FirstOrDefault(IsProject);
            if (path != null) { try { LoadProjectFromPath(path); } catch (Exception ex) { Program.Logger.Log(ex); } }
        });
        Program.RemoteProcess.ProcessAttached += OnProcessChange;
        Program.RemoteProcess.ProcessClosed += OnProcessChange;
        memoryViewControl.ChangeType += ChangeType;
        memoryViewControl.KeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case Key.Delete: RemoveSelectedNodes(); break;
                case Key.F2: EditSelectedNodeName(); break;
                case Key.C when e.KeyModifiers == KeyModifiers.Control: CopySelectedNodesToClipboard(); break;
                case Key.V when e.KeyModifiers == KeyModifiers.Control: PasteNodeFromClipboardToSelection(); break;
                default: return;
            }
            e.Handled = true;
        };
        var ticks = 0;
        refresh.Tick += (_, _) =>
        {
            memoryViewControl.InvalidateVisual();
            if (++ticks % 4 == 0 && Program.RemoteProcess.IsValid && updateProcessInformationsTask?.IsCompleted != false)
                updateProcessInformationsTask = Program.RemoteProcess.UpdateProcessInformationsAsync();
        };
        Opened += (_, _) =>
        {
            pluginManager.LoadAllPlugins(Path.Combine(AppContext.BaseDirectory, Constants.PluginsFolder), Program.Logger);
            BuildMenus();
            SetProject(new ReClassNetProject());
            if (Program.CommandLineArgs.FileName is { } file)
            {
                try { LoadProjectFromPath(file); } catch (Exception ex) { Program.Logger.Log(ex); }
            }
            else LinkedWindowFeatures.CreateDefaultClass();
            if (Program.CommandLineArgs[Constants.CommandLineOptions.AttachTo] is { } processName) AttachToProcess(processName);
            refresh.Start();
        };
        Closing += async (_, e) =>
        {
            refresh.Stop();
            loadSymbolsTaskToken?.Cancel();
            var tasks = new[] { updateProcessInformationsTask, loadSymbolsTask }.Where(t => t != null && !t.IsCompleted).ToArray();
            if (tasks.Length == 0) return;
            e.Cancel = true;
            try { await Task.WhenAll(tasks); } catch (OperationCanceledException) { }
            Close();
        };
        Closed += (_, _) =>
        {
            Program.RemoteProcess.ProcessAttached -= OnProcessChange;
            Program.RemoteProcess.ProcessClosed -= OnProcessChange;
            if (currentProject != null) ClassNode.ClassCreated -= currentProject.AddClass;
            pluginManager.UnloadAllPlugins();
        };
    }

    private static bool IsProject(string path) => Path.GetExtension(path)?.ToLowerInvariant() is
        ReClassNetFile.FileExtension or ReClassFile.FileExtension or ReClassQtFile.FileExtension;

    private static string WindowTitle() => (Program.Settings.RandomizeWindowTitle ?
        Util.Utils.RandomString(Program.GlobalRandom.Next(15,20)) : Constants.ApplicationName) + " (" + Constants.Platform + ")";

    private void OnProcessChange(RemoteProcess process)
    {
        Title = WindowTitle() + (process.UnderlayingProcess == null ? "" : " – " + process.UnderlayingProcess.Name);
        if (process.UnderlayingProcess is { } info) processLabel.Text = $"{info.Name} ({info.Id})";
        else processLabel[!TextBlock.TextProperty] = UiText.Bind("No process selected");
    }

    internal static MenuItem Item(string label, Action action)
    {
        var item = new MenuItem { [!MenuItem.HeaderProperty] = UiText.Bind(label) };
        item.Click += (_, _) => { try { action(); } catch (Exception ex) { Program.Logger.Log(ex); } };
        return item;
    }

    internal static MenuItem Group(string label, params MenuItem[] items) {
        var group = new MenuItem { [!MenuItem.HeaderProperty] = UiText.Bind(label) };
        foreach (var item in items) group.Items.Add(item);
        return group;
    }
    private MenuItem AsyncItem(string label, Func<Task> action, string shortcut = null)
    {
        var item = Item(label, async () => { try { await action(); } catch (Exception ex) { Program.Logger.Log(ex); } });
        if (shortcut != null) item.HotKey = KeyGesture.Parse(shortcut);
        return item;
    }

    private void BuildMenus()
    {
        var file = Group("_File",
            Item("New project", () => { SetProject(new ReClassNetProject()); LinkedWindowFeatures.CreateDefaultClass(); }),
            AsyncItem("Open…", async () => { if (await ShowOpenProjectFileDialog() is { } p) LoadProjectFromPath(p); }, "Ctrl+O"),
            AsyncItem("Merge…", async () => { if (await ShowOpenProjectFileDialog() is { } p) LoadProjectFromPath(p, ref currentProject); }),
            AsyncItem("Save", () => Save(false), "Ctrl+S"), AsyncItem("Save as…", () => Save(true), "Ctrl+Shift+S"), Item("Quit", Close));
        var edit = Group("_Class", Item("New class", () => LinkedWindowFeatures.CreateDefaultClass()),
            AsyncItem("Go to class…", async () => { if (await Dialogs.Choose(this,"Go to class",currentProject.Classes,c => c.Name) is { } n) CurrentClassNode = n; }, "Ctrl+F"),
            Item("Remove class", () => { if (CurrentClassNode != null) currentProject.Remove(CurrentClassNode); }),
            Item("Show class hierarchy", () => projectView.EnableClassHierarchyView = !projectView.EnableClassHierarchyView),
            Item("Expand all", () => projectView.ExpandAll()), Item("Collapse all", () => projectView.CollapseAll()),
            Item("Remove unused classes", () => currentProject.RemoveUnusedClasses()), Item("Enumerations…", () => new EnumListForm(currentProject).Show(this)));
        var process = Group("_Process", AsyncItem("Attach…", BrowseProcess),
            Item("Reattach", () => AttachToProcess(Program.Settings.LastProcess)), Item("Detach", Program.RemoteProcess.Close),
            Item("Modules and sections", () => new ProcessInfoForm(Program.RemoteProcess).Show(this)),
            Item("Memory scanner", () => new ScannerForm(Program.RemoteProcess).Show(this)),
            Item("Named addresses", () => new NamedAddressesForm(Program.RemoteProcess).Show(this)),
            Item("Little endian", () => Program.RemoteProcess.BitConverter = EndianBitConverter.Little),
            Item("Big endian", () => Program.RemoteProcess.BitConverter = EndianBitConverter.Big));
        foreach (var a in Enum.GetValues<ControlRemoteProcessAction>()) process.Items.Add(Item(a.ToString(), () => Program.RemoteProcess.ControlRemoteProcess(a)));
        if (OperatingSystem.IsWindows())
        {
            process.Items.Add(AsyncItem("Load PDB…", async () => { if (await Dialogs.Open(this,"Program database","*.pdb") is { } p) Program.RemoteProcess.Symbols.LoadSymbolsFromPDB(p); }));
            process.Items.Add(Item("Load module symbols", LoadAllSymbolsForCurrentProcess));
        }
        MainMenu.Items.Add(file); MainMenu.Items.Add(edit); MainMenu.Items.Add(process);
        MainMenu.Items.Add(Group("_Code", Item("Generate C++", () => ShowCodeGeneratorForm(new CppCodeGenerator(CurrentProject.TypeMapping))),
            Item("Generate C#", () => ShowCodeGeneratorForm(new CSharpCodeGenerator()))));
        MainMenu.Items.Add(Group("_Tools", Item("Settings…", () => new SettingsForm(Program.Settings,CurrentProject.TypeMapping).ShowDialog(this)),
            Item("Plugins…", () => new PluginForm(pluginManager).ShowDialog(this)), Item("Log", ((GuiLogger)Program.Logger).ShowForm),
            Item("About", () => Dialogs.Window("About ReClass.NET",420,160,new TextBlock { Margin=new Thickness(18),Text=Constants.ApplicationName + " " + Constants.ApplicationVersion + Environment.NewLine + Constants.HomepageUrl }).ShowDialog(this))));
        void Tool(string label, Avalonia.Media.IImage image, Action action)
        {
            var button = new Button { Content = new Image { Source = image, Width=16,Height=16 } };
            button.Click += (_, _) => action();
            button.Padding = new Thickness(4); button[!ToolTip.TipProperty] = UiText.Bind(label);
            toolbar.Children.Add(button);
        }
        Tool("Attach to process",Properties.Resources.B16x16_Magnifier,async () => { try { await BrowseProcess(); } catch (Exception ex) { Program.Logger.Log(ex); } });
        Tool("New class",Properties.Resources.B16x16_Class_Type, () => LinkedWindowFeatures.CreateDefaultClass());
        foreach (var t in NodeTypesBuilder.Types)
        {
            var node=BaseNode.CreateInstanceFromType(t,false);
            node.GetUserInterfaceInfo(out var label,out var image);
            Tool(label,image,() => ReplaceSelectedNodesWithType(t));
        }
        memoryViewControl.ContextMenu = new ContextMenu { ItemsSource = new MenuItem[] {
            Group("Change type", NodeTypesBuilder.Types.Select(t => Item(t.Name.Replace("Node",""), () => ReplaceSelectedNodesWithType(t))).ToArray()),
            Item("Add bytes…", () => AskAddOrInsertBytes("Add bytes", AddBytesToClass)),
            Item("Insert bytes…", () => AskAddOrInsertBytes("Insert bytes", InsertBytesInClass)),
            Item("Rename", EditSelectedNodeName), Item("Copy", CopySelectedNodesToClipboard), Item("Paste", PasteNodeFromClipboardToSelection),
            Item("Remove", RemoveSelectedNodes), Item("Hide", HideSelectedNodes), Item("Unhide children", UnhideChildNodes),
            Item("Unhide above", UnhideNodesAbove), Item("Unhide below", UnhideNodesBelow),
            Item("Create class from selection",CreateClassFromSelection), Item("Dissect nodes",DissectSelection),
            Item("Search for equal values",SearchForEqualValues), Item("Shrink class",ShrinkClass),
            AsyncItem("Copy address",async () => { if (memoryViewControl.GetSelectedNodes().FirstOrDefault() is { } n) await Clipboard.SetTextAsync(n.Address.ToString("X")); }),
            Item("Generate code for class",() => { if (CurrentClassNode != null) ShowPartialCodeGeneratorForm(new[] { CurrentClassNode }); }),
            Item("Find what writes here", () => FindWhatInteractsWithSelectedNode(true)), Item("Find what accesses here", () => FindWhatInteractsWithSelectedNode(false))
        } };
    }

    private async Task Save(bool choosePath)
    {
        var path = currentProject.Path;
        if (choosePath || string.IsNullOrEmpty(path)) path = await Dialogs.Save(this,"ReClass.NET project",ReClassNetFile.FileExtension);
        if (path == null) return;
        new ReClassNetFile(currentProject).Save(path, Program.Logger);
        currentProject.Path = path;
    }

    private async Task BrowseProcess()
    {
        var browser = new ProcessBrowserForm(Program.Settings.LastProcess);
        if (await browser.ShowDialog<ProcessInfo>(this) is { } info)
        {
            AttachToProcess(info);
            if (browser.LoadSymbols && OperatingSystem.IsWindows()) LoadAllSymbolsForCurrentProcess();
        }
    }

    private async void ChangeType(HotSpot spot)
    {
        if (spot.Type == HotSpotType.ChangeEnumType && spot.Node is EnumNode en)
        {
            if (await Dialogs.Choose(this,"Select enumeration",currentProject.Enums,e => e.Name) is { } value)
            {
                var previousSize=en.MemorySize; en.ChangeEnum(value);
                if (en.MemorySize != previousSize) en.GetParentContainer()?.ChildHasChanged(en);
            }
        }
        else if (spot.Type == HotSpotType.ChangeWrappedType && spot.Node is BaseWrapperNode wrapper)
        {
            if (await Dialogs.Choose(this,"Select node type",NodeTypesBuilder.Types,t => UiText.Get(t.Name)) is { } t)
            {
                var inner = BaseNode.CreateInstanceFromType(t);
                if (wrapper.CanChangeInnerNodeTo(inner)) wrapper.ChangeInnerNode(inner);
            }
        }
        else if (spot.Node is FunctionNode function)
        {
            var none=new ClassNode(false) { Name=UiText.Get("(None)") };
            if (await Dialogs.Choose(this,"Select class",currentProject.Classes.Prepend(none),c => c.Name) is { } chosen)
                function.BelongsToClass=chosen==none ? null : chosen;
        }
        else if (await Dialogs.Choose(this,"Select class",currentProject.Classes,c => c.Name) is { } c)
        {
            if (spot.Node is BaseWrapperNode w && w.CanChangeInnerNodeTo(c) && (!w.GetRootWrapperNode().ShouldPerformCycleCheckForInnerNode() || IsCycleFree(w.GetParentClass(),c))) w.ChangeInnerNode(c);
        }
        memoryViewControl.InvalidateVisual();
    }
}
