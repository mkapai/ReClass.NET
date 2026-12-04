using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using ReClassNET.CodeGenerator;
using ReClassNET.Controls;
using ReClassNET.Core;
using ReClassNET.DataExchange.ReClass;
using ReClassNET.Extensions;
using ReClassNET.Logger;
using ReClassNET.Memory;
using ReClassNET.Nodes;
using ReClassNET.Plugins;
using ReClassNET.Project;
using ReClassNET.UI;
using ReClassNET.Util.Conversion;
using Path = System.IO.Path;

namespace ReClassNET.Forms;

public partial class MainForm : Window
{
    private readonly WrapPanel toolbar = new() { Margin = new Thickness(6, 4) };
    private readonly ProjectView projectView = new();
    private readonly MemoryViewControl memoryViewControl = new();
    private readonly ScrollViewer memoryScroll;
    private readonly TextBlock status = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock selectionLabel = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock processLabel = new() { [!TextBlock.TextProperty] = UiText.Bind("No process selected"), VerticalAlignment = VerticalAlignment.Center };
    private readonly Ellipse processDot = new() { Width = 8, Height = 8, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock endianLabel = new();
    private readonly TextBlock themeLabel = new();
    private readonly TextBlock classNameLabel = new() { FontWeight = FontWeight.SemiBold, FontSize = 13.5, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock classAddressLabel = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock classSizeLabel = new();
    private readonly Button classAddressButton = new() { Classes = { "pill-btn" }, [!ToolTip.TipProperty] = UiText.Bind("Edit class address") };
    private readonly StackPanel classQuickActions = new() { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
    private readonly PluginManager pluginManager;
    private readonly DispatcherTimer refresh = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private Task updateProcessInformationsTask, loadSymbolsTask;
    private CancellationTokenSource loadSymbolsTaskToken;
    private ReClassNetProject currentProject;
    private ClassNode subscribedClass;
    private MenuItem hierarchyMenuItem, littleEndianMenuItem, bigEndianMenuItem, changeTypeMenuItem;

    public ReClassNetProject CurrentProject => currentProject;
    public ProjectView ProjectView => projectView;
    public Menu MainMenu { get; } = new();

    public ClassNode CurrentClassNode
    {
        get => memoryViewControl.Node;
        set
        {
            if (memoryViewControl.Node == value) return;
            if (subscribedClass != null)
            {
                subscribedClass.NameChanged -= OnCurrentClassChanged;
                subscribedClass.NodesChanged -= OnCurrentClassChanged;
            }
            memoryViewControl.Node = value;
            projectView.SelectedClass = value;
            subscribedClass = value;
            if (subscribedClass != null)
            {
                subscribedClass.NameChanged += OnCurrentClassChanged;
                subscribedClass.NodesChanged += OnCurrentClassChanged;
            }
            UpdateClassHeader();
        }
    }

    public MainForm()
    {
        Title = WindowTitle();
        UiTheme.StyleWindow(this);
        Width = 1240;
        Height = 780;
        MinWidth = 720;
        MinHeight = 420;
        pluginManager = new PluginManager(new DefaultPluginHost(this, Program.RemoteProcess, Program.Logger));

        projectView.ClassSelected += n => CurrentClassNode = n;
        projectView.EnumDoubleClicked += async e =>
        {
            try { await new EnumEditorForm(e).ShowDialog<bool>(this); }
            catch (Exception ex) { Program.Logger.Log(ex); }
        };

        var sidebarFilter = new TextBox
        {
            [!TextBox.WatermarkProperty] = UiText.Bind("Filter classes & enums…"),
            Margin = new Thickness(8, 0, 8, 6)
        };
        sidebarFilter.TextChanged += (_, _) => projectView.ApplyFilter(sidebarFilter.Text);

        var sidebarHeader = new DockPanel { Margin = new Thickness(10, 8, 6, 6) };
        var projectTitle = new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Project"), VerticalAlignment = VerticalAlignment.Center };
        projectTitle.Classes.Add("section-title");
        var sidebarButtons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 2,
            Children =
            {
                IconButton("New class", Properties.Resources.B16x16_Button_Class_Add, () => LinkedWindowFeatures.CreateDefaultClass()),
                IconButton("Expand all", Properties.Resources.B16x16_Tree_Expand, () => projectView.ExpandAll()),
                IconButton("Collapse all", Properties.Resources.B16x16_Tree_Collapse, () => projectView.CollapseAll())
            }
        };
        DockPanel.SetDock(sidebarButtons, Dock.Right);
        sidebarHeader.Children.Add(sidebarButtons);
        sidebarHeader.Children.Add(projectTitle);

        var sidebarDock = new DockPanel();
        DockPanel.SetDock(sidebarHeader, Dock.Top);
        DockPanel.SetDock(sidebarFilter, Dock.Top);
        sidebarDock.Children.Add(sidebarHeader);
        sidebarDock.Children.Add(sidebarFilter);
        sidebarDock.Children.Add(projectView);

        var sidebarBorder = new Border
        {
            BorderThickness = new Thickness(0, 0, 1, 0),
            Child = sidebarDock
        };
        UiTheme.BindResource(sidebarBorder, Border.BackgroundProperty, "AppSidebarBg");
        UiTheme.BindResource(sidebarBorder, Border.BorderBrushProperty, "AppBorderBrush");

        projectView.ContextMenu = new ContextMenu
        {
            ItemsSource = new Control[]
            {
                Item("New class", () => LinkedWindowFeatures.CreateDefaultClass()),
                Item("Rename class", async () =>
                {
                    if (projectView.SelectedClass is { } cls && await Dialogs.Prompt(this, "Rename class", cls.Name) is { } name && !string.IsNullOrWhiteSpace(name))
                    {
                        cls.Name = name;
                        UpdateClassHeader();
                        memoryViewControl.InvalidateVisual();
                    }
                }),
                Item("Remove class", () => { if (projectView.SelectedClass is { } cls) currentProject.Remove(cls); }),
                Item("Generate code for class", () => { if (projectView.SelectedClass is { } cls) ShowPartialCodeGeneratorForm(new[] { cls }); }),
                new Separator(),
                Item("New enumeration", async () =>
                {
                    var item = EnumDescription.Default;
                    if (await new EnumEditorForm(item).ShowDialog<bool>(this)) currentProject.AddEnum(item);
                }),
                Item("Edit enumeration…", async () =>
                {
                    if (projectView.SelectedEnum is { } e) await new EnumEditorForm(e).ShowDialog<bool>(this);
                }),
                Item("Remove enumeration", () => { if (projectView.SelectedEnum is { } e) currentProject.RemoveEnum(e); })
            }
        };

        // Class workspace header bar
        classAddressLabel.FontFamily = UiTheme.GetMonoFontFamily();
        classAddressButton.Content = classAddressLabel;
        classAddressButton.Click += async (_, _) =>
        {
            try
            {
                if (CurrentClassNode is not { } cls) return;
                if (await Dialogs.Prompt(this, "Edit class address", cls.AddressFormula) is { } formula && !string.IsNullOrWhiteSpace(formula))
                {
                    cls.AddressFormula = formula.Trim();
                    UpdateClassHeader();
                    memoryViewControl.InvalidateVisual();
                }
            }
            catch (Exception ex) { Program.Logger.Log(ex); }
        };

        var add8Btn = QuickPill("+8 B", "Add 8 bytes", () => AddBytesToActiveClass(8));
        var add64Btn = QuickPill("+64 B", "Add 64 bytes", () => AddBytesToActiveClass(64));
        var codeBtn = QuickPill("C++", "Generate code for class", () => { if (CurrentClassNode != null) ShowPartialCodeGeneratorForm(new[] { CurrentClassNode }); });
        classQuickActions.Children.Add(add8Btn);
        classQuickActions.Children.Add(add64Btn);
        classQuickActions.Children.Add(codeBtn);

        var classHeaderRow = new DockPanel();
        DockPanel.SetDock(classQuickActions, Dock.Right);
        classHeaderRow.Children.Add(classQuickActions);
        classHeaderRow.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { classNameLabel, classAddressButton, UiTheme.MakeBadge(classSizeLabel) }
        });

        var classHeaderBar = new Border
        {
            Padding = new Thickness(12, 6),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = classHeaderRow
        };
        UiTheme.BindResource(classHeaderBar, Border.BackgroundProperty, "AppHeaderBg");
        UiTheme.BindResource(classHeaderBar, Border.BorderBrushProperty, "AppBorderBrush");

        memoryScroll = new ScrollViewer
        {
            Content = memoryViewControl,
            Background = Program.Settings.BackgroundColor.ToBrush(),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        memoryScroll.ScrollChanged += (_, _) => memoryViewControl.InvalidateVisual();

        var workspaceDock = new DockPanel();
        DockPanel.SetDock(classHeaderBar, Dock.Top);
        workspaceDock.Children.Add(classHeaderBar);
        workspaceDock.Children.Add(memoryScroll);

        var split = new Grid { ColumnDefinitions = new ColumnDefinitions("250,4,*") };
        var divider = new GridSplitter { ResizeDirection = GridResizeDirection.Columns };
        Grid.SetColumn(sidebarBorder, 0);
        Grid.SetColumn(divider, 1);
        Grid.SetColumn(workspaceDock, 2);
        split.Children.Add(sidebarBorder);
        split.Children.Add(divider);
        split.Children.Add(workspaceDock);

        // Top chrome (Menu + Toolbar)
        var menuSeparator = UiTheme.MakeDivider(vertical: false);
        menuSeparator.Margin = new Thickness(0);
        var topChromeStack = new StackPanel
        {
            Children = { MainMenu, menuSeparator, toolbar }
        };
        var topChrome = new Border
        {
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = topChromeStack
        };
        UiTheme.BindResource(topChrome, Border.BackgroundProperty, "AppToolbarBg");
        UiTheme.BindResource(topChrome, Border.BorderBrushProperty, "AppBorderBrush");

        // Bottom status bar
        UpdateProcessIndicator(false);
        var attachPill = new Button
        {
            Classes = { "pill-btn" },
            [!ToolTip.TipProperty] = UiText.Bind("Click to attach process"),
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Center,
                Children = { processDot, processLabel }
            }
        };
        attachPill.Click += async (_, _) =>
        {
            try { await BrowseProcess(); }
            catch (Exception ex) { Program.Logger.Log(ex); }
        };

        selectionLabel.Classes.Add("muted");
        status.Classes.Add("muted");

        UpdateEndianLabel();
        var endianPill = new Button
        {
            Classes = { "pill-btn" },
            Content = endianLabel,
            [!ToolTip.TipProperty] = UiText.Bind("Toggle endianness")
        };
        endianPill.Click += (_, _) =>
        {
            var isLittle = Program.RemoteProcess.BitConverter == EndianBitConverter.Little;
            SetEndianness(!isLittle);
        };

        var platformText = new TextBlock { Text = Constants.Platform, FontSize = 11.5 };
        platformText.Classes.Add("muted");
        var platformBadge = UiTheme.MakeBadge(platformText);

        UpdateThemeLabel();
        var themePill = new Button
        {
            Classes = { "pill-btn" },
            Content = themeLabel,
            [!ToolTip.TipProperty] = UiText.Bind("Toggle theme")
        };
        themePill.Click += (_, _) =>
        {
            var next = UiTheme.IsDarkThemeActive() ? "Light" : "Dark";
            Program.Settings.AppTheme = next;
            UiTheme.ApplyTheme(next, Program.Settings, syncCanvasIfPreset: true);
            UpdateThemeLabel();
        };
        UiTheme.ThemeChanged += UpdateThemeLabel;

        var rightStatus = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { selectionLabel, endianPill, platformBadge, themePill }
        };
        var leftStatus = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { attachPill, status }
        };
        var statusRow = new DockPanel();
        DockPanel.SetDock(rightStatus, Dock.Right);
        statusRow.Children.Add(rightStatus);
        statusRow.Children.Add(leftStatus);

        var statusBar = new Border
        {
            Padding = new Thickness(10, 4),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Child = statusRow
        };
        UiTheme.BindResource(statusBar, Border.BackgroundProperty, "AppStatusBarBg");
        UiTheme.BindResource(statusBar, Border.BorderBrushProperty, "AppBorderBrush");

        var root = new DockPanel();
        DockPanel.SetDock(topChrome, Dock.Top);
        DockPanel.SetDock(statusBar, Dock.Bottom);
        root.Children.Add(topChrome);
        root.Children.Add(statusBar);
        root.Children.Add(split);
        Content = root;

        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, (_, e) =>
        {
            e.DragEffects = e.DataTransfer.TryGetFiles()?.Any(f => IsProject(f.TryGetLocalPath())) == true
                ? DragDropEffects.Copy
                : DragDropEffects.None;
        });
        AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            var path = e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).FirstOrDefault(IsProject);
            if (path != null) { try { LoadProjectFromPath(path); } catch (Exception ex) { Program.Logger.Log(ex); } }
        });

        Program.RemoteProcess.ProcessAttached += OnProcessChange;
        Program.RemoteProcess.ProcessClosed += OnProcessChange;
        memoryViewControl.ChangeType += ChangeType;
        memoryViewControl.SelectionChanged += UpdateSelectionStatus;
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

        BuildMenus();
        BuildToolbarAndContextMenu();
        UpdateSelectionStatus();
        UpdateClassHeader();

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
            BuildToolbarAndContextMenu();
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
            UiTheme.ThemeChanged -= UpdateThemeLabel;
            if (subscribedClass != null)
            {
                subscribedClass.NameChanged -= OnCurrentClassChanged;
                subscribedClass.NodesChanged -= OnCurrentClassChanged;
            }
            Program.RemoteProcess.ProcessAttached -= OnProcessChange;
            Program.RemoteProcess.ProcessClosed -= OnProcessChange;
            DetachProjectEvents();
            pluginManager.UnloadAllPlugins();
        };
    }

    public void RefreshWindowTitle()
    {
        var process = Program.RemoteProcess?.UnderlayingProcess;
        Title = WindowTitle() + (process == null ? "" : " – " + process.Name);
    }

    public void InvalidateMemoryView()
    {
        if (memoryScroll != null && Program.Settings != null)
        {
            memoryScroll.Background = Program.Settings.BackgroundColor.ToBrush();
        }
        memoryViewControl.InvalidateVisual();
        UpdateClassHeader();
    }

    private void OnCurrentClassChanged(BaseNode _)
    {
        Dispatcher.UIThread.Post(UpdateClassHeader);
    }

    private void UpdateClassHeader()
    {
        if (CurrentClassNode is { } cls)
        {
            classNameLabel.Text = cls.Name;
            classAddressLabel.Text = $"0x{cls.AddressFormula}";
            classSizeLabel[!TextBlock.TextProperty] = UiText.Bind("{0} bytes", cls.MemorySize);
            classAddressButton.IsEnabled = true;
            classQuickActions.IsVisible = true;
        }
        else
        {
            classNameLabel[!TextBlock.TextProperty] = UiText.Bind("No class selected");
            classAddressLabel.Text = "—";
            classSizeLabel.Text = "0 B";
            classAddressButton.IsEnabled = false;
            classQuickActions.IsVisible = false;
        }
    }

    private void UpdateSelectionStatus()
    {
        var nodes = memoryViewControl.GetSelectedNodes();
        if (nodes.Count == 0)
        {
            selectionLabel.Text = string.Empty;
        }
        else
        {
            selectionLabel[!TextBlock.TextProperty] = UiText.Bind("{0} nodes, {1} bytes", nodes.Count, nodes.Sum(n => n.Node.MemorySize));
        }
    }

    private void UpdateProcessIndicator(bool attached)
    {
        UiTheme.BindResource(processDot, Shape.FillProperty, attached ? "AppSuccessBrush" : "AppTextMuted");
    }

    private void UpdateEndianLabel()
    {
        var isLittle = Program.RemoteProcess.BitConverter == EndianBitConverter.Little;
        endianLabel[!TextBlock.TextProperty] = UiText.Bind(isLittle ? "LE" : "BE");
    }

    private void UpdateThemeLabel()
    {
        themeLabel[!TextBlock.TextProperty] = UiText.Bind(UiTheme.IsDarkThemeActive() ? "Dark" : "Light");
    }

    private void SetEndianness(bool little)
    {
        Program.RemoteProcess.BitConverter = little ? EndianBitConverter.Little : EndianBitConverter.Big;
        if (littleEndianMenuItem != null) littleEndianMenuItem.IsChecked = little;
        if (bigEndianMenuItem != null) bigEndianMenuItem.IsChecked = !little;
        UpdateEndianLabel();
        memoryViewControl.InvalidateVisual();
    }

    private void AddBytesToActiveClass(int bytes)
    {
        if (CurrentClassNode == null) return;
        CurrentClassNode.AddBytes(bytes);
        UpdateClassHeader();
        memoryViewControl.InvalidateVisual();
    }

    private static Button IconButton(string tooltipKey, Avalonia.Media.IImage image, Action action)
    {
        var button = new Button
        {
            Classes = { "icon-btn" },
            Content = new Image { Source = image, Width = 16, Height = 16 },
            [!ToolTip.TipProperty] = UiText.Bind(tooltipKey)
        };
        button.Click += (_, _) => { try { action(); } catch (Exception ex) { Program.Logger.Log(ex); } };
        return button;
    }

    private static Button QuickPill(string text, string tooltipKey, Action action)
    {
        var button = new Button
        {
            Classes = { "pill-btn" },
            Content = text,
            [!ToolTip.TipProperty] = UiText.Bind(tooltipKey)
        };
        button.Click += (_, _) => { try { action(); } catch (Exception ex) { Program.Logger.Log(ex); } };
        return button;
    }

    private static bool IsProject(string path) => !string.IsNullOrEmpty(path) && Path.GetExtension(path)?.ToLowerInvariant() is
        ReClassNetFile.FileExtension or ReClassFile.FileExtension or ReClassQtFile.FileExtension;

    private static string WindowTitle() => (Program.Settings.RandomizeWindowTitle
        ? Util.Utils.RandomString(Program.GlobalRandom.Next(15, 20))
        : Constants.ApplicationName) + " (" + Constants.Platform + ")";

    private void OnProcessChange(RemoteProcess process)
    {
        Dispatcher.UIThread.Post(() =>
        {
            RefreshWindowTitle();
            if (process.UnderlayingProcess is { } info)
            {
                processLabel.ClearValue(TextBlock.TextProperty);
                processLabel.Text = $"{info.Name} ({info.Id})";
                UpdateProcessIndicator(true);
            }
            else
            {
                processLabel[!TextBlock.TextProperty] = UiText.Bind("No process selected");
                UpdateProcessIndicator(false);
            }
            memoryViewControl.InvalidateVisual();
        });
    }

    internal static MenuItem Item(string label, Action action, Avalonia.Media.IImage icon = null, string shortcut = null)
    {
        var item = new MenuItem { [!MenuItem.HeaderProperty] = UiText.Bind(label) };
        if (icon != null) item.Icon = new Image { Source = icon, Width = 16, Height = 16 };
        if (shortcut != null) item.InputGesture = KeyGesture.Parse(shortcut);
        item.Click += (_, _) => { try { action(); } catch (Exception ex) { Program.Logger.Log(ex); } };
        return item;
    }

    internal static MenuItem Group(string label, params Control[] items)
    {
        var group = new MenuItem { [!MenuItem.HeaderProperty] = UiText.Bind(label) };
        foreach (var item in items) group.Items.Add(item);
        return group;
    }

    private MenuItem AsyncItem(string label, Func<Task> action, string shortcut = null, Avalonia.Media.IImage icon = null)
    {
        var item = Item(label, async () => { try { await action(); } catch (Exception ex) { Program.Logger.Log(ex); } }, icon, shortcut);
        if (shortcut != null) item.HotKey = KeyGesture.Parse(shortcut);
        return item;
    }

    private void BuildMenus()
    {
        MainMenu.Items.Clear();

        var file = Group("_File",
            Item("New project", () => { SetProject(new ReClassNetProject()); LinkedWindowFeatures.CreateDefaultClass(); }, Properties.Resources.B16x16_Page_White_Stack),
            AsyncItem("Open…", async () => { if (await ShowOpenProjectFileDialog() is { } p) LoadProjectFromPath(p); }, "Ctrl+O", Properties.Resources.B16x16_Folder),
            AsyncItem("Merge…", async () => { if (await ShowOpenProjectFileDialog() is { } p) LoadProjectFromPath(p, ref currentProject); }, icon: Properties.Resources.B16x16_Folder_Add),
            new Separator(),
            AsyncItem("Save", () => Save(false), "Ctrl+S", Properties.Resources.B16x16_Save),
            AsyncItem("Save as…", () => Save(true), "Ctrl+Shift+S", Properties.Resources.B16x16_Save_As),
            new Separator(),
            Item("Quit", Close, Properties.Resources.B16x16_Quit));

        hierarchyMenuItem = Item("Show class hierarchy", () =>
        {
            projectView.EnableClassHierarchyView = !projectView.EnableClassHierarchyView;
            hierarchyMenuItem.IsChecked = projectView.EnableClassHierarchyView;
        });
        hierarchyMenuItem.ToggleType = MenuItemToggleType.CheckBox;
        hierarchyMenuItem.IsChecked = projectView.EnableClassHierarchyView;

        var edit = Group("_Class",
            Item("New class", () => LinkedWindowFeatures.CreateDefaultClass(), Properties.Resources.B16x16_Button_Class_Add),
            AsyncItem("Go to class…", async () => { if (await Dialogs.Choose(this, "Go to class", currentProject.Classes, c => c.Name) is { } n) CurrentClassNode = n; }, "Ctrl+F", Properties.Resources.B16x16_Magnifier),
            Item("Remove class", () => { if (CurrentClassNode != null) currentProject.Remove(CurrentClassNode); }, Properties.Resources.B16x16_Button_Class_Remove),
            new Separator(),
            hierarchyMenuItem,
            Item("Expand all", () => projectView.ExpandAll(), Properties.Resources.B16x16_Tree_Expand),
            Item("Collapse all", () => projectView.CollapseAll(), Properties.Resources.B16x16_Tree_Collapse),
            new Separator(),
            Item("Remove unused classes", () => currentProject.RemoveUnusedClasses()),
            Item("Enumerations…", () => new EnumListForm(currentProject).Show(this), Properties.Resources.B16x16_Enum_Type));

        littleEndianMenuItem = Item("Little endian", () => SetEndianness(true));
        littleEndianMenuItem.ToggleType = MenuItemToggleType.Radio;
        littleEndianMenuItem.GroupName = "Endianness";
        littleEndianMenuItem.IsChecked = Program.RemoteProcess.BitConverter == EndianBitConverter.Little;

        bigEndianMenuItem = Item("Big endian", () => SetEndianness(false));
        bigEndianMenuItem.ToggleType = MenuItemToggleType.Radio;
        bigEndianMenuItem.GroupName = "Endianness";
        bigEndianMenuItem.IsChecked = Program.RemoteProcess.BitConverter == EndianBitConverter.Big;

        var process = Group("_Process",
            AsyncItem("Attach…", BrowseProcess, icon: Properties.Resources.B16x16_Magnifier),
            Item("Reattach", () => AttachToProcess(Program.Settings.LastProcess), Properties.Resources.B16x16_Arrow_Refresh),
            Item("Detach", Program.RemoteProcess.Close, Properties.Resources.B16x16_Magnifier_Remove),
            new Separator(),
            Item("Modules and sections", () => new ProcessInfoForm(Program.RemoteProcess).Show(this), Properties.Resources.B16x16_Category),
            Item("Memory scanner", () => new ScannerForm(Program.RemoteProcess).Show(this), Properties.Resources.B16x16_Magnifier_Arrow),
            Item("Named addresses", () => new NamedAddressesForm(Program.RemoteProcess).Show(this), Properties.Resources.B16x16_Text_List_Bullets),
            new Separator(),
            littleEndianMenuItem,
            bigEndianMenuItem,
            new Separator());

        foreach (var a in Enum.GetValues<ControlRemoteProcessAction>())
            process.Items.Add(Item(a.ToString(), () => Program.RemoteProcess.ControlRemoteProcess(a)));

        if (OperatingSystem.IsWindows())
        {
            process.Items.Add(new Separator());
            process.Items.Add(AsyncItem("Load PDB…", async () => { if (await Dialogs.Open(this, "Program database", "*.pdb") is { } p) Program.RemoteProcess.Symbols.LoadSymbolsFromPDB(p); }, icon: Properties.Resources.B16x16_Pdb));
            process.Items.Add(Item("Load module symbols", LoadAllSymbolsForCurrentProcess));
        }

        MainMenu.Items.Add(file);
        MainMenu.Items.Add(edit);
        MainMenu.Items.Add(process);
        MainMenu.Items.Add(Group("_Code",
            Item("Generate C++", () => ShowCodeGeneratorForm(new CppCodeGenerator(CurrentProject.TypeMapping)), Properties.Resources.B16x16_Page_Code_Cpp),
            Item("Generate C#", () => ShowCodeGeneratorForm(new CSharpCodeGenerator()), Properties.Resources.B16x16_Page_Code_Csharp)));
        MainMenu.Items.Add(Group("_Tools",
            Item("Settings…", () => new SettingsForm(Program.Settings, CurrentProject.TypeMapping).ShowDialog(this), Properties.Resources.B16x16_Settings_Edit),
            Item("Plugins…", () => new PluginForm(pluginManager).ShowDialog(this), Properties.Resources.B16x16_Plugin),
            Item("Log", ((GuiLogger)Program.Logger).ShowForm, Properties.Resources.B16x16_Information),
            new Separator(),
            Item("About", ShowAboutDialog, Properties.Resources.B16x16_Help)));
    }

    private void BuildToolbarAndContextMenu()
    {
        toolbar.Children.Clear();

        void Tool(string label, Avalonia.Media.IImage image, Action action)
        {
            var button = new Button
            {
                Classes = { "toolbar-btn" },
                Content = new Image { Source = image, Width = 16, Height = 16 },
                [!ToolTip.TipProperty] = UiText.Bind(label)
            };
            button.Click += (_, _) => { try { action(); } catch (Exception ex) { Program.Logger.Log(ex); } };
            toolbar.Children.Add(button);
        }

        void AsyncTool(string label, Avalonia.Media.IImage image, Func<Task> action)
        {
            var button = new Button
            {
                Classes = { "toolbar-btn" },
                Content = new Image { Source = image, Width = 16, Height = 16 },
                [!ToolTip.TipProperty] = UiText.Bind(label)
            };
            button.Click += async (_, _) => { try { await action(); } catch (Exception ex) { Program.Logger.Log(ex); } };
            toolbar.Children.Add(button);
        }

        AsyncTool("Open…", Properties.Resources.B16x16_Folder, async () => { if (await ShowOpenProjectFileDialog() is { } p) LoadProjectFromPath(p); });
        AsyncTool("Save", Properties.Resources.B16x16_Save, () => Save(false));
        toolbar.Children.Add(UiTheme.MakeDivider());

        AsyncTool("Attach to process", Properties.Resources.B16x16_Magnifier, BrowseProcess);
        Tool("Memory scanner", Properties.Resources.B16x16_Magnifier_Arrow, () => new ScannerForm(Program.RemoteProcess).Show(this));
        Tool("New class", Properties.Resources.B16x16_Class_Type, () => LinkedWindowFeatures.CreateDefaultClass());
        toolbar.Children.Add(UiTheme.MakeDivider());

        foreach (var group in NodeTypesBuilder.Groups)
        {
            foreach (var t in group)
            {
                var node = BaseNode.CreateInstanceFromType(t, false);
                node.GetUserInterfaceInfo(out var label, out var image);
                Tool(label, image, () => ReplaceSelectedNodesWithType(t));
            }
            toolbar.Children.Add(UiTheme.MakeDivider());
        }

        var pluginTypes = NodeTypesBuilder.Types.Except(NodeTypesBuilder.Groups.SelectMany(g => g)).ToList();
        if (pluginTypes.Count > 0)
        {
            foreach (var t in pluginTypes)
            {
                var node = BaseNode.CreateInstanceFromType(t, false);
                node.GetUserInterfaceInfo(out var label, out var image);
                Tool(label, image, () => ReplaceSelectedNodesWithType(t));
            }
            toolbar.Children.Add(UiTheme.MakeDivider());
        }

        Tool("Generate C++", Properties.Resources.B16x16_Page_Code_Cpp, () => ShowCodeGeneratorForm(new CppCodeGenerator(CurrentProject.TypeMapping)));
        Tool("Settings…", Properties.Resources.B16x16_Settings_Edit, () => new SettingsForm(Program.Settings, CurrentProject.TypeMapping).ShowDialog(this));

        var typeItems = NodeTypesBuilder.Types.Select(t =>
        {
            var node = BaseNode.CreateInstanceFromType(t, false);
            node.GetUserInterfaceInfo(out var label, out var image);
            return (Control)Item(label, () => ReplaceSelectedNodesWithType(t), image);
        }).ToArray();

        changeTypeMenuItem = Group("Change type", typeItems);

        memoryViewControl.ContextMenu = new ContextMenu
        {
            ItemsSource = new Control[]
            {
                changeTypeMenuItem,
                new Separator(),
                Item("Add bytes…", () => AskAddOrInsertBytes("Add bytes", AddBytesToClass), Properties.Resources.B16x16_Button_Add_Bytes_X),
                Item("Insert bytes…", () => AskAddOrInsertBytes("Insert bytes", InsertBytesInClass), Properties.Resources.B16x16_Button_Insert_Bytes_X),
                new Separator(),
                Item("Rename", EditSelectedNodeName, Properties.Resources.B16x16_Textfield_Rename, "F2"),
                Item("Copy", CopySelectedNodesToClipboard, Properties.Resources.B16x16_Page_Copy, "Ctrl+C"),
                Item("Paste", PasteNodeFromClipboardToSelection, Properties.Resources.B16x16_Page_Paste, "Ctrl+V"),
                Item("Remove", RemoveSelectedNodes, Properties.Resources.B16x16_Button_Delete, "Delete"),
                new Separator(),
                Item("Hide", HideSelectedNodes),
                Item("Unhide children", UnhideChildNodes),
                Item("Unhide above", UnhideNodesAbove),
                Item("Unhide below", UnhideNodesBelow),
                new Separator(),
                Item("Create class from selection", CreateClassFromSelection, Properties.Resources.B16x16_Button_Class_Add),
                Item("Dissect nodes", DissectSelection),
                Item("Search for equal values", SearchForEqualValues, Properties.Resources.B16x16_Magnifier),
                Item("Shrink class", ShrinkClass),
                new Separator(),
                AsyncItem("Copy address", async () =>
                {
                    if (memoryViewControl.GetSelectedNodes().FirstOrDefault() is { } n && Clipboard != null)
                        await Clipboard.SetTextAsync(n.Address.ToString("X"));
                }),
                Item("Generate code for class", () => { if (CurrentClassNode != null) ShowPartialCodeGeneratorForm(new[] { CurrentClassNode }); }, Properties.Resources.B16x16_Page_Code),
                new Separator(),
                Item("Find what writes here", () => FindWhatInteractsWithSelectedNode(true), Properties.Resources.B16x16_Find_Write),
                Item("Find what accesses here", () => FindWhatInteractsWithSelectedNode(false), Properties.Resources.B16x16_Find_Access)
            }
        };
    }

    private void ShowAboutDialog()
    {
        var window = Dialogs.Window("About ReClass.NET", 460, 220, null);
        var header = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 14,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new Image { Source = Properties.Resources.B32x32_Cogs, Width = 36, Height = 36 },
                new StackPanel
                {
                    Spacing = 4,
                    Children =
                    {
                        new TextBlock { Text = Constants.ApplicationName, FontSize = 18, FontWeight = FontWeight.SemiBold },
                        new TextBlock { [!TextBlock.TextProperty] = UiText.Bind("Version {0} ({1})", Constants.ApplicationVersion, Constants.Platform), Classes = { "muted" } },
                        new SelectableTextBlock { Text = Constants.HomepageUrl, FontSize = 12 }
                    }
                }
            }
        };
        var card = new Border { Classes = { "card" }, Child = header };
        var close = Dialogs.PrimaryButton("Close", window.Close);
        window.Content = Dialogs.Panel(card, bottom: Dialogs.RightRow(close));
        window.ShowDialog(this);
    }

    private async Task Save(bool choosePath)
    {
        var path = currentProject.Path;
        if (choosePath || string.IsNullOrEmpty(path)) path = await Dialogs.Save(this, "ReClass.NET project", ReClassNetFile.FileExtension);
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
        try
        {
            if (spot.Type == HotSpotType.ChangeEnumType && spot.Node is EnumNode en)
            {
                if (await Dialogs.Choose(this, "Select enumeration", currentProject.Enums, e => e.Name) is { } value)
                {
                    var previousSize = en.MemorySize;
                    en.ChangeEnum(value);
                    if (en.MemorySize != previousSize) en.GetParentContainer()?.ChildHasChanged(en);
                }
            }
            else if (spot.Type == HotSpotType.ChangeWrappedType && spot.Node is BaseWrapperNode wrapper)
            {
                if (await Dialogs.Choose(this, "Select node type", NodeTypesBuilder.Types, t =>
                {
                    var inst = BaseNode.CreateInstanceFromType(t, false);
                    inst.GetUserInterfaceInfo(out var lbl, out _);
                    return UiText.Get(lbl);
                }) is { } t)
                {
                    var inner = BaseNode.CreateInstanceFromType(t);
                    if (wrapper.CanChangeInnerNodeTo(inner)) wrapper.ChangeInnerNode(inner);
                }
            }
            else if (spot.Node is FunctionNode function)
            {
                var none = new ClassNode(false) { Name = UiText.Get("(None)") };
                if (await Dialogs.Choose(this, "Select class", currentProject.Classes.Prepend(none), c => c.Name) is { } chosen)
                    function.BelongsToClass = chosen == none ? null : chosen;
            }
            else if (await Dialogs.Choose(this, "Select class", currentProject.Classes, c => c.Name) is { } c)
            {
                if (spot.Node is BaseWrapperNode w && w.CanChangeInnerNodeTo(c) && (!w.GetRootWrapperNode().ShouldPerformCycleCheckForInnerNode() || IsCycleFree(w.GetParentClass(), c))) w.ChangeInnerNode(c);
            }
            memoryViewControl.InvalidateVisual();
            UpdateClassHeader();
        }
        catch (Exception ex) { Program.Logger.Log(ex); }
    }
}
