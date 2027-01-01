using JerryWorkstation.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using static JerryWorkstation.App.Pages.Ui;

namespace JerryWorkstation.App.Pages;

internal enum Section { Home, Library, Canvas, Compare, Topology }

internal abstract class StudioPage : Page
{
    protected readonly MainWindow Shell;
    protected WorkspaceDesign Design => Shell.Design;
    protected PlanGroup ActiveGroup => Design.ActiveGroup();
    protected DesignBoard Board => Design.Active();
    protected string GroupName => ActiveGroup.Name;
    protected string Side => GroupName;
    protected StudioPage(MainWindow shell)
    {
        Shell = shell;
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
        Background = null;
    }
    // Plans and boards are replaced on edit. Compare node/edge values as well so
    // restoring an equivalent snapshot keeps page controls and scroll positions.
    private ProjectPlan? _rendered;
    private bool _glass;
    private static bool SameBoard(DesignBoard left, DesignBoard right) =>
        ReferenceEquals(left, right) || (left.Nodes.SequenceEqual(right.Nodes) && left.Edges.SequenceEqual(right.Edges));

    private static bool SameGroups(PlanGroup[] left, PlanGroup[] right)
    {
        if (ReferenceEquals(left, right)) return true;
        if (left.Length != right.Length) return false;
        for (int i = 0; i < left.Length; i++)
        {
            if (left[i].Id != right[i].Id || left[i].Name != right[i].Name || !SameBoard(left[i].Board, right[i].Board))
                return false;
        }
        return true;
    }

    private bool IsCurrent(ProjectPlan next)
    {
        if (_glass != Shell.Glass || _rendered?.Design is not { } previous) return false;
        if (ReferenceEquals(_rendered, next)) return true;
        return _rendered == (next with { Design = previous })
            && previous.ActiveGroup().Id == Design.ActiveGroup().Id
            && (this is not ComparisonPage || (previous.ComparisonLeftId == Design.ComparisonLeftId
                && previous.ComparisonRightId == Design.ComparisonRightId))
            && SameGroups(previous.AllGroups(), Design.AllGroups());
    }

    internal void Display()
    {
        if (!IsCurrent(Shell.Plan))
        {
            Refresh();
            RememberState();
        }
        else if (this is HomePage tree) tree.SetMotion();
    }

    // Used after in-place edits, e.g. a node drag or adding one library item.
    internal void RememberState()
    {
        _rendered = Shell.Plan;
        _glass = Shell.Glass;
    }

    protected abstract void Refresh();
    internal virtual void Deactivate() { }
    protected void Goto(Section section) => Shell.Go(section);

    protected FrameworkElement Empty(string message)
    {
        var stack = Stack(12, Icon("Architecture", 38), Txt((Loc.English ? $"{GroupName} is empty" : $"{GroupName} 还没有组件"), 17, White, true), Txt(message, 12.5, Muted),
            ActionButton(Loc.Pick("打开技术选型", "Open catalog"), () => Goto(Section.Library), "\uE710", true));
        stack.MaxWidth = 380;
        foreach (FrameworkElement item in stack.Children) item.HorizontalAlignment = HorizontalAlignment.Center;
        stack.HorizontalAlignment = HorizontalAlignment.Center;
        stack.VerticalAlignment = VerticalAlignment.Center;
        return Card(stack, pad: 20, radius: 18);
    }
    protected Button AddButton(ComponentInfo info, bool full = false)
    {
        bool added = Board.Has(info.Id);
        var btn = ActionButton(added ? Loc.Pick("已加入 · 查看购物车", "Added · View cart") : (Loc.English ? $"Add to {GroupName}" : $"加入 {GroupName}"), () =>
        {
            if (Board.Has(info.Id)) Shell.FocusGlobalCart();
            else Shell.ChangeBoard(Studio.Add(Board, info.Id), (Loc.English ? $"Added {info.Name} to {GroupName}" : $"已将 {info.Name} 加入「{GroupName}」"));
        }, added ? "\uE73E" : "\uE710", !added);
        if (full) { btn.HorizontalAlignment = HorizontalAlignment.Stretch; btn.Height = 36; btn.CornerRadius = new CornerRadius(18); }
        return btn;
    }
}
