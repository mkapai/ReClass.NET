using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using ReClassNET.Nodes;
using ReClassNET.Project;

namespace ReClassNET.Controls;

public class ProjectView : TreeView
{
    protected override Type StyleKeyOverride => typeof(TreeView);

    public event Action<ClassNode> ClassSelected;
    public event Action<EnumDescription> EnumDoubleClicked;

    private readonly TreeViewItem classes = new() { [!TreeViewItem.HeaderProperty] = UiText.Bind("Classes"), IsExpanded = true };
    private readonly TreeViewItem enums = new() { [!TreeViewItem.HeaderProperty] = UiText.Bind("Enumerations"), IsExpanded = true };
    private string filterText = string.Empty;

    public ProjectView()
    {
        Items.Add(classes);
        Items.Add(enums);
        SelectionChanged += (_, _) => { if (SelectedClass is { } node) ClassSelected?.Invoke(node); };
        DoubleTapped += (_, _) => { if (SelectedEnum is { } e) EnumDoubleClicked?.Invoke(e); };
    }

    public ClassNode SelectedClass
    {
        get => (SelectedItem as TreeViewItem)?.Tag as ClassNode;
        set => SelectedItem = classes.Items.OfType<TreeViewItem>().FirstOrDefault(i => i.Tag == value);
    }

    public EnumDescription SelectedEnum => (SelectedItem as TreeViewItem)?.Tag as EnumDescription;

    private bool hierarchy;
    public bool EnableClassHierarchyView
    {
        get => hierarchy;
        set
        {
            hierarchy = value;
            RebuildAll();
        }
    }

    public void ApplyFilter(string query)
    {
        filterText = query?.Trim() ?? string.Empty;
        ApplyFilterToItems();
    }

    private void ApplyFilterToItems()
    {
        var hasFilter = !string.IsNullOrEmpty(filterText);
        foreach (var item in classes.Items.OfType<TreeViewItem>())
        {
            var node = item.Tag as ClassNode;
            item.IsVisible = !hasFilter || (node?.Name?.Contains(filterText, StringComparison.OrdinalIgnoreCase) == true);
        }
        foreach (var item in enums.Items.OfType<TreeViewItem>())
        {
            var e = item.Tag as EnumDescription;
            item.IsVisible = !hasFilter || (e?.Name?.Contains(filterText, StringComparison.OrdinalIgnoreCase) == true);
        }
        if (hasFilter)
        {
            classes.IsExpanded = true;
            enums.IsExpanded = true;
        }
    }

    private void RebuildAll()
    {
        foreach (var item in classes.Items.OfType<TreeViewItem>())
        {
            Rebuild(item, new HashSet<ClassNode>());
        }
    }

    private void Rebuild(TreeViewItem item, HashSet<ClassNode> path)
    {
        var node = (ClassNode)item.Tag;
        item.Items.Clear();
        if (!hierarchy || !path.Add(node)) return;
        foreach (var child in node.Nodes.OfType<BaseWrapperNode>().Select(w => w.ResolveMostInnerNode()).OfType<ClassNode>().Distinct())
        {
            if (path.Contains(child)) continue;
            var view = new TreeViewItem { Header = child.Name, Tag = child };
            item.Items.Add(view);
            Rebuild(view, path);
        }
        path.Remove(node);
    }

    public void ExpandAll() { foreach (var item in Items.OfType<TreeViewItem>()) ExpandSubTree(item); }
    public void CollapseAll() { foreach (var item in Items.OfType<TreeViewItem>()) CollapseSubTree(item); }
    public void Clear() { classes.Items.Clear(); enums.Items.Clear(); }

    public void AddClass(ClassNode n)
    {
        var item = new TreeViewItem { Header = n.Name, Tag = n };
        classes.Items.Add(item);
        Rebuild(item, new HashSet<ClassNode>());
        ApplyFilterToItems();
    }

    public void AddClasses(IEnumerable<ClassNode> nodes) { foreach (var n in nodes) AddClass(n); }

    public void AddEnum(EnumDescription e)
    {
        enums.Items.Add(new TreeViewItem { Header = e.Name, Tag = e });
        ApplyFilterToItems();
    }

    public void RemoveEnum(EnumDescription e) => enums.Items.Remove(enums.Items.OfType<TreeViewItem>().FirstOrDefault(i => i.Tag == e));
    public void AddEnums(IEnumerable<EnumDescription> values) { foreach (var e in values) AddEnum(e); }

    public void RemoveClass(ClassNode n)
    {
        classes.Items.Remove(classes.Items.OfType<TreeViewItem>().FirstOrDefault(i => i.Tag == n));
        if (hierarchy) RebuildAll();
    }

    public void UpdateClassNode(ClassNode n)
    {
        var i = classes.Items.OfType<TreeViewItem>().FirstOrDefault(item => item.Tag == n);
        if (i != null) i.Header = n.Name;
        if (hierarchy) RebuildAll();
        ApplyFilterToItems();
    }
}
