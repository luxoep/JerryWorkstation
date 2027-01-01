using JerryWorkstation.App.Pages;
using JerryWorkstation.App.Services;
using JerryWorkstation.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using static JerryWorkstation.App.Pages.Ui;
using static JerryWorkstation.App.Services.Visuals;

namespace JerryWorkstation.App.Controls;

internal sealed class GlobalCartPane : UserControl
{
    private readonly MainWindow _shell;
    private readonly Border _card;
    private readonly Border _totalBadge;
    private readonly TextBlock _totalText;
    private readonly Button _addGroupBtn;
    private readonly Button _manageGroupBtn;
    private readonly TextBlock _groupCount = Single("", 11.5, Muted, true);
    private readonly Button _undoMoveBtn;
    private (Guid Project, WorkspaceDesign Before, WorkspaceDesign After)? _lastMove;
    private readonly StackPanel _groupsPanel = Row(6);
    private readonly List<Button> _groupPills = [];
    private readonly TextBlock _emptyBanner;
    private readonly StackPanel _itemsPanel = Stack(6);
    private readonly Dictionary<string, CartItemRow> _rowPool = new();
    private readonly TextBlock _reqSummary = Single("", 11.5, Muted);
    private readonly Button _reviewBtn;
    private readonly Button _previewButton;
    private readonly TextBlock _reviewLabel;
    private readonly StackPanel _reviewList = Stack(6);
    private readonly Flyout _reviewFlyout;

    private readonly MenuFlyoutItem _renameItem;
    private readonly MenuFlyoutItem _duplicateItem;
    private readonly MenuFlyoutItem _deleteItem;

    private ProjectPlan? _renderedPlan;
    private bool? _renderedGlass;
    private string[] _renderedNodeOrder = [];
    private string? _lastActiveGroupId;
    private int _lastActiveGroupIndex = -1;

    internal GlobalCartPane(MainWindow shell, GlobalCartPane? previous = null)
    {
        _lastMove = previous?._lastMove;
        _shell = shell;
        Width = 278;

        _totalText = Single(Loc.Pick("0 项", "0 items"), 11, Aqua, true);
        _totalBadge = new Border
        {
            Background = Brush(0x1c0866c5),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(7, 2, 7, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _totalText
        };

        var collapseBtn = Round("\uE76C", Loc.Pick("收起购物车", "Collapse cart"), () => _shell.SetGlobalCartOpen(false));
        collapseBtn.Width = collapseBtn.Height = 24;
        collapseBtn.CornerRadius = new CornerRadius(12);
        collapseBtn.Content = Symbol("\uE76C", 11);

        var header = Columns(6,
            (0, Symbol("\uE7BF", 14, Aqua)),
            (-1, Single(Loc.Pick("全局购物车", "Project cart"), 14, White, true)),
            (0, _totalBadge),
            (0, collapseBtn));

        _addGroupBtn = CompactIconButton("\uE710", Loc.Pick("新建分组", "New group"));
        _addGroupBtn.Click += (_, _) => ShowNameFlyout(_addGroupBtn, Loc.Pick("新建方案分组", "New design group"), "", Loc.Pick("例如：内网 Web 方案", "e.g. Internal web app"), name =>
        {
            if (_shell.Design.AllGroups().Any(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)))
                return Loc.Pick("已存在同名分组。", "This group name is taken.");
            _shell.ChangeDesign(_shell.Design.AddGroup(name), (Loc.English ? $"Created {name}" : $"已新建分组「{name}」"));
            return null;
        });

        _manageGroupBtn = CompactIconButton("\uE712", Loc.Pick("管理当前分组", "Manage current group"));

        _renameItem = new MenuFlyoutItem { Text = Loc.Pick("重命名…", "Rename…"), Icon = Symbol("\uE8AC", 13) };
        _duplicateItem = new MenuFlyoutItem { Text = Loc.Pick("复制为新分组…", "Duplicate group…"), Icon = Symbol("\uE8C8", 13) };
        _deleteItem = new MenuFlyoutItem { Text = Loc.Pick("删除此分组", "Delete group"), Icon = Symbol("\uE74D", 13) };

        _renameItem.Click += (_, _) =>
        {
            var group = _shell.Design.ActiveGroup();
            DispatcherQueue.TryEnqueue(() => ShowNameFlyout(_manageGroupBtn, (Loc.English ? $"Rename {group.Name}" : $"重命名「{group.Name}」"), group.Name, Loc.Pick("输入分组名称", "Group name"), name =>
            {
                if (_shell.Design.AllGroups().Any(g => g.Id != group.Id && string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)))
                    return Loc.Pick("已存在同名分组。", "This group name is taken.");
                _shell.ChangeDesign(_shell.Design.RenameGroup(group.Id, name), (Loc.English ? $"Renamed to {name}" : $"已重命名为「{name}」"));
                return null;
            }));
        };
        _duplicateItem.Click += (_, _) =>
        {
            var group = _shell.Design.ActiveGroup();
            var suffix = Loc.Pick(" 副本", " copy");
            var suggested = group.Name.Length + suffix.Length <= 30
                ? group.Name + suffix
                : group.Name[..(30 - suffix.Length)] + suffix;
            DispatcherQueue.TryEnqueue(() => ShowNameFlyout(_manageGroupBtn, Loc.Pick("复制为新分组", "Duplicate group"), suggested, Loc.Pick("输入新分组名称", "New group name"), name =>
            {
                if (_shell.Design.AllGroups().Any(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)))
                    return Loc.Pick("已存在同名分组。", "This group name is taken.");
                _shell.ChangeDesign(_shell.Design.DuplicateGroup(group.Id, name), (Loc.English ? $"Copied as {name}" : $"已复制为「{name}」"));
                return null;
            }));
        };
        _deleteItem.Click += async (_, _) => await _shell.RunCommand(ConfirmDeleteActiveGroupAsync);

        var groupMenu = new MenuFlyout
        {
            Placement = FlyoutPlacementMode.BottomEdgeAlignedRight
        };
        groupMenu.Items.Add(_renameItem);
        groupMenu.Items.Add(_duplicateItem);
        groupMenu.Items.Add(new MenuFlyoutSeparator());
        groupMenu.Items.Add(_deleteItem);
        groupMenu.Opening += (_, _) =>
        {
            var groups = _shell.Design.AllGroups();
            var active = _shell.Design.ActiveGroup();
            _renameItem.Text = (Loc.English ? $"Rename {active.Name}…" : $"重命名「{active.Name}」…");
            _deleteItem.IsEnabled = groups.Length > 1;
        };

        _manageGroupBtn.Flyout = groupMenu;

        _undoMoveBtn = CompactAction(Loc.Pick("撤销移动", "Undo move"), "\uE7A7", UndoMove);
        _undoMoveBtn.Visibility = Visibility.Collapsed;
        ToolTipService.SetToolTip(_undoMoveBtn, Loc.Pick("恢复上次移动前的组件、位置和连线。编辑方案后失效。", "Restore components, locations and links before your next edit."));
        var groupBarHeader = Columns(5,
            (-1, _groupCount),
            (0, _undoMoveBtn),
            (0, _addGroupBtn),
            (0, _manageGroupBtn));

        var groupScroller = new ScrollViewer
        {
            Content = _groupsPanel,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollMode = ScrollMode.Disabled,
            Padding = new Thickness(0, 0, 0, 3)
        };

        var groupSection = Stack(6, groupBarHeader, groupScroller);

        _emptyBanner = Txt(Loc.Pick("当前分组暂无组件，可在左侧浏览适用方向后加入。", "Browse the catalog and add components to this group."), 12, Muted);
        _emptyBanner.Margin = new Thickness(4, 10, 4, 10);

        var itemsHost = Stack(4, _emptyBanner, _itemsPanel);
        var itemsScroll = new ScrollViewer
        {
            Content = itemsHost,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Disabled,
            Padding = new Thickness(0, 0, 6, 0),
            Margin = new Thickness(0, 0, -6, 0)
        };

        var editReqBtn = CompactIconButton("\uE70F", Loc.Pick("编辑项目需求", "Edit requirements"));
        editReqBtn.Click += (_, _) => _shell.EditDetails();

        _reviewLabel = Single(Loc.Pick("0 项核对", "Checks · 0"), 11, Muted, true);
        _reviewFlyout = new Flyout
        {
            Placement = FlyoutPlacementMode.TopEdgeAlignedLeft,
            Content = new StackPanel
            {
                Spacing = 8,
                MaxWidth = 280,
                Children = { Single(Loc.Pick("工作台核对项", "Design checks"), 13, White, true), _reviewList }
            }
        };
        _reviewBtn = new Button
        {
            Content = Row(4, Symbol("\uE946", 11.5, Muted), _reviewLabel),
            Background = Brush(0x99ffffff),
            BorderBrush = Brush(0x22163868),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(8, 4, 8, 4),
            VerticalAlignment = VerticalAlignment.Center,
            Flyout = _reviewFlyout
        };
        AutomationProperties.SetName(_reviewBtn, Loc.Pick("工作台核对项", "Design checks"));

        var canvasBtn = CompactAction(Loc.Pick("画布", "Canvas"), "\uE71B", () => _shell.Go(Section.Canvas));
        var compareBtn = CompactAction(Loc.Pick("对比", "Compare"), "\uE8AB", () => _shell.Go(Section.Compare));

        _previewButton = ActionButton("", _shell.PreviewPresets, "\uE8BD", true);
        _previewButton.HorizontalAlignment = HorizontalAlignment.Stretch;
        _previewButton.HorizontalContentAlignment = HorizontalAlignment.Center;
        _previewButton.CornerRadius = new CornerRadius(14);
        var footer = Stack(8,
            Line(),
            _previewButton,
            Columns(6, (-1, _reqSummary), (0, editReqBtn)),
            Columns(6, (-1, _reviewBtn), (0, canvasBtn), (0, compareBtn)));

        var rootGrid = new Grid { RowSpacing = 10 };
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        rootGrid.Children.Add(header);
        Grid.SetRow(groupSection, 1); rootGrid.Children.Add(groupSection);
        Grid.SetRow(itemsScroll, 2); rootGrid.Children.Add(itemsScroll);
        Grid.SetRow(footer, 3); rootGrid.Children.Add(footer);

        _card = new Border
        {
            Background = Glass(true),
            BorderBrush = Brush(0xf4ffffff),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(12),
            Child = rootGrid
        };
        Content = _card;
    }

    public void SetCompact(bool narrow) => Width = narrow ? 256 : 278;

    public void Sync(ProjectPlan plan, bool glass)
    {
        // Undo is valid only until the next design change, even when the visible cart looks identical.
        if (_lastMove is { } move && (move.Project != plan.Id || !ReferenceEquals(move.After, plan.Design)))
            _lastMove = null;
        _undoMoveBtn.Visibility = _lastMove.HasValue ? Visibility.Visible : Visibility.Collapsed;
        bool glassChanged = _renderedGlass != glass;
        bool planChanged = !IsSameState(_renderedPlan, plan);
        if (!glassChanged && !planChanged) return;

        if (glassChanged)
        {
            _card.Background = Glass(glass);
            _renderedGlass = glass;
        }
        if (!planChanged) return;

        _renderedPlan = plan;
        var design = plan.Design!;
        var groups = design.AllGroups();
        var active = design.ActiveGroup();
        int total = design.TotalComponents();

        _totalText.Text = Loc.English ? (total == 1 ? "1 item" : $"{total} items") : $"{total} 项";
        bool room = design.CanAddGroup();
        _groupCount.Text = (Loc.English ? $"Groups  {groups.Length}/{WorkspaceDesign.MaxGroups}" : $"方案分组  {groups.Length}/{WorkspaceDesign.MaxGroups}");
        _addGroupBtn.IsEnabled = _duplicateItem.IsEnabled = room;
        _duplicateItem.Text = room ? Loc.Pick("复制为新分组…", "Duplicate group…") : (Loc.English ? $"Limit of {WorkspaceDesign.MaxGroups} groups reached" : $"已达 {WorkspaceDesign.MaxGroups} 组上限");
        string hint = room ? Loc.Pick("新建分组", "New group") : (Loc.English ? $"Remove a group before adding or copying another. Maximum {WorkspaceDesign.MaxGroups}." : $"最多 {WorkspaceDesign.MaxGroups} 组。删除一个分组后可以继续新建或复制。");
        ToolTipService.SetToolTip(_addGroupBtn, hint);
        ToolTipService.SetToolTip(_groupCount, hint);
        AutomationProperties.SetName(_addGroupBtn, hint);
        SyncGroupPills(groups, active.Id);
        SyncItems(groups, active);
        SyncFooter(plan, active.Board);
    }

    private static bool IsSameState(ProjectPlan? previous, ProjectPlan next)
    {
        if (previous is null || previous.Design is not { } prevDesign || next.Design is not { } nextDesign)
            return false;
        if (ReferenceEquals(previous, next)) return true;
        if (previous.Users != next.Users || previous.Intranet != next.Intranet || previous.WindowsServer != next.WindowsServer
            || previous.Offline != next.Offline || previous.Mobile != next.Mobile || previous.Realtime != next.Realtime)
            return false;
        if (prevDesign.ActiveGroup().Id != nextDesign.ActiveGroup().Id) return false;

        var left = prevDesign.AllGroups();
        var right = nextDesign.AllGroups();
        if (ReferenceEquals(left, right)) return true;
        if (left.Length != right.Length) return false;
        for (int i = 0; i < left.Length; i++)
        {
            if (left[i].Id != right[i].Id || left[i].Name != right[i].Name) return false;
            if (!SameBoard(left[i].Board, right[i].Board)) return false;
        }
        return true;
    }

    private static bool SameBoard(DesignBoard left, DesignBoard right) =>
        ReferenceEquals(left, right) || (left.Nodes.SequenceEqual(right.Nodes) && left.Edges.SequenceEqual(right.Edges));

    private void SyncGroupPills(PlanGroup[] groups, string activeId)
    {
        while (_groupPills.Count < groups.Length)
        {
            var pill = new Button
            {
                CornerRadius = new CornerRadius(11),
                Padding = new Thickness(9, 4, 9, 4),
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center
            };
            pill.Click += (sender, _) =>
            {
                if (((Button)sender).Tag is not string id) return;
                if (id == _shell.Design.ActiveGroup().Id) return;
                var target = _shell.Design.FindGroup(id);
                if (target is null) return;
                _shell.ChangeDesign(_shell.Design.SelectGroup(id), (Loc.English ? $"Switched to {target.Name}" : $"已切换至「{target.Name}」"));
            };
            _groupPills.Add(pill);
            _groupsPanel.Children.Add(pill);
        }

        for (int i = 0; i < _groupPills.Count; i++)
        {
            var pill = _groupPills[i];
            if (i >= groups.Length)
            {
                pill.Visibility = Visibility.Collapsed;
                pill.Tag = null;
                continue;
            }
            var group = groups[i];
            bool active = group.Id == activeId;
            pill.Visibility = Visibility.Visible;
            pill.Tag = group.Id;
            pill.Content = Single($"{group.Name} ({group.Board.Nodes.Length})", 11.5, active ? 0xff096adeu : White, true);
            pill.Background = Brush(active ? 0x1f096adeu : 0xaaffffffu);
            pill.BorderBrush = Brush(active ? 0x70096adeu : 0x22163868u);
            AutomationProperties.SetName(pill, (Loc.English ? $"{group.Name}, {group.Board.Nodes.Length} items" : $"{group.Name}，{group.Board.Nodes.Length} 项"));
        }
    }

    private void SyncItems(PlanGroup[] groups, PlanGroup active)
    {
        var nodes = active.Board.Nodes.OrderBy(n => Knowledge.Order(n.Id)).ToArray();
        _emptyBanner.Visibility = nodes.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

        int activeIndex = Array.FindIndex(groups, g => g.Id == active.Id);
        bool isSameGroupUpdate = _lastActiveGroupId == active.Id;
        bool groupChanged = _lastActiveGroupId is not null && !isSameGroupUpdate;
        int groupDir = (_lastActiveGroupIndex >= 0 && activeIndex >= 0 && activeIndex < _lastActiveGroupIndex) ? -1 : 1;
        _lastActiveGroupId = active.Id;
        _lastActiveGroupIndex = activeIndex;

        var previousIds = isSameGroupUpdate ? new HashSet<string>(_renderedNodeOrder) : null;
        var ids = nodes.Select(n => n.Id).ToArray();
        bool orderChanged = !_renderedNodeOrder.SequenceEqual(ids);
        if (orderChanged)
        {
            _itemsPanel.Children.Clear();
            _renderedNodeOrder = ids;
        }

        string? previousCategory = null;
        foreach (var node in nodes)
        {
            if (orderChanged)
            {
                var tech = Studio.Info(node.Id);
                if (previousCategory != tech.Category)
                {
                    var heading = Single(tech.Category, 11.5, ColorOf(tech.Icon), true);
                    heading.Margin = new Thickness(5, previousCategory == null ? 0 : 4, 0, 0);
                    _itemsPanel.Children.Add(heading);
                    previousCategory = tech.Category;
                }
            }
            if (!_rowPool.TryGetValue(node.Id, out var row))
            {
                row = new CartItemRow(this, Studio.Info(node.Id));
                _rowPool[node.Id] = row;
            }
            row.Update(node, active.Id);
            if (orderChanged) _itemsPanel.Children.Add(row.Root);
            if (isSameGroupUpdate && previousIds is not null && !previousIds.Contains(node.Id))
                Visuals.Reveal(row.Root, 14f, 0f, 240);
        }

        if (groupChanged)
            Visuals.Reveal(nodes.Length > 0 ? (UIElement)_itemsPanel : _emptyBanner, groupDir * 16f, 0f, 240);
    }

    private void SyncFooter(ProjectPlan plan, DesignBoard board)
    {
        var label = board.Nodes.Length == 0 ? Loc.Pick("浏览预制示例", "Explore starters")
            : Loc.English ? $"Preview stack · {board.Nodes.Length}" : $"预览选型效果 · {board.Nodes.Length} 项";
        ((TextBlock)((StackPanel)_previewButton.Content).Children[1]).Text = label;
        AutomationProperties.SetName(_previewButton, label);
        var parts = new List<string>(5)
        {
            (Loc.English ? $"{plan.Users} users" : $"{plan.Users} 人"),
            plan.Intranet ? Loc.Pick("仅内网", "Intranet only") : Loc.Pick("未限定内网", "No intranet restriction"),
            plan.WindowsServer ? Loc.Pick("已有 Windows Server", "Windows Server available") : Loc.Pick("未确认 Windows Server", "Windows Server unconfirmed")
        };
        _reqSummary.Text = string.Join(" · ", parts);
        if (plan.Mobile) parts.Add(Loc.Pick("手机", "Mobile"));
        if (plan.Offline) parts.Add(Loc.Pick("离线", "Offline"));
        if (plan.Realtime) parts.Add(Loc.Pick("实时", "Real time"));
        var full = string.Join(" · ", parts);
        AutomationProperties.SetName(_reqSummary, full);
        ToolTipService.SetToolTip(_reqSummary, full);

        var checks = Studio.Review(board, plan).ToArray();
        bool hasWarnings = checks.Length > 0 && board.Nodes.Length > 0;
        var icon = (FontIcon)((StackPanel)_reviewBtn.Content).Children[0];
        uint accent = hasWarnings ? 0xff994f09u : Muted;
        icon.Foreground = Brush(accent);
        _reviewLabel.Foreground = Brush(accent);
        _reviewLabel.Text = board.Nodes.Length == 0 ? Loc.Pick("核对项", "Checks") : (Loc.English ? $"Checks · {checks.Length}" : $"{checks.Length} 项核对");
        _reviewBtn.Background = Brush(hasWarnings ? 0x1a994f09u : 0x99ffffffu);
        _reviewBtn.BorderBrush = Brush(hasWarnings ? 0x40994f09u : 0x22163868u);

        _reviewList.Children.Clear();
        if (checks.Length == 0)
        {
            _reviewList.Children.Add(Txt(Loc.Pick("当前未触发待核对项。上线前仍需实测环境与兼容性。", "No open checks. Verify the target environment and compatibility before launch."), 12, Muted));
        }
        else
        {
            foreach (var check in checks)
                _reviewList.Children.Add(Txt("• " + check, 12, White));
        }
        ToolTipService.SetToolTip(_reviewBtn, checks.Length == 0 ? Loc.Pick("当前无待核对项", "No open checks") : string.Join("\n", checks));
    }

    private void ShowNameFlyout(FrameworkElement anchor, string title, string initialText, string placeholder, Func<string, string?> onCommit)
    {
        var input = new TextBox
        {
            Text = initialText,
            PlaceholderText = placeholder,
            MaxLength = 30,
            Width = 220
        };
        var error = new TextBlock
        {
            Foreground = Brush(0xffa82723),
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            Visibility = Visibility.Collapsed
        };
        var flyout = new Flyout
        {
            Placement = FlyoutPlacementMode.BottomEdgeAlignedRight
        };

        var openedFor = _shell.Design;
        bool submitted = false;
        void Submit()
        {
            if (submitted || _shell.IsPresenting) return;
            var trimmed = input.Text.Trim();
            string? message;
            try
            {
                if (!ReferenceEquals(openedFor, _shell.Design)) message = Loc.Pick("方案已更改，请重新打开此菜单。", "The design changed. Open this menu again.");
                else if (trimmed.Length == 0) message = Loc.Pick("请输入分组名称。", "Enter a group name.");
                else message = onCommit(trimmed);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                message = ex.Message;
            }
            if (message is not null)
            {
                error.Text = message;
                error.Visibility = Visibility.Visible;
                return;
            }
            submitted = true;
            flyout.Hide();
        }

        var confirm = ActionButton(Loc.Pick("确认", "Confirm"), Submit, primary: true);
        confirm.HorizontalAlignment = HorizontalAlignment.Right;
        input.KeyDown += (_, e) =>
        {
            if (e.Key != VirtualKey.Enter) return;
            e.Handled = true;
            Submit();
        };

        flyout.Content = Stack(8, Single(title, 13, White, true), input, error, confirm);
        flyout.Opened += (_, _) =>
        {
            input.Focus(FocusState.Programmatic);
            input.SelectAll();
        };
        flyout.ShowAt(anchor);
    }

    private async Task ConfirmDeleteActiveGroupAsync()
    {
        var design = _shell.Design;
        var groups = design.AllGroups();
        var active = design.ActiveGroup();
        if (groups.Length <= 1) return;

        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            RequestedTheme = ElementTheme.Light,
            Title = (Loc.English ? $"Delete {active.Name}?" : $"删除分组「{active.Name}」？"),
            Content = (Loc.English ? $"This removes the group, its {active.Board.Nodes.Length} components and their links." : $"将删除该分组及其中的 {active.Board.Nodes.Length} 个组件和关联连线。"),
            PrimaryButtonText = Loc.Pick("删除分组", "Delete group"),
            CloseButtonText = Loc.Pick("取消", "Cancel"),
            DefaultButton = ContentDialogButton.Close
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        if (!ReferenceEquals(_shell.Design, design)) return;
        _shell.ChangeDesign(design.RemoveGroup(active.Id), (Loc.English ? $"Deleted {active.Name}" : $"已删除分组「{active.Name}」"));
    }

    private async Task TransferAsync(WorkspaceDesign design, ComponentInfo info, string sourceId, PlanGroup target, bool move)
    {
        if (_shell.IsPresenting || !ReferenceEquals(design, _shell.Design) || target.Board.Has(info.Id)) return;
        var source = design.FindGroup(sourceId);
        if (source is null || !source.Board.Has(info.Id) || source.Id == target.Id) return;
        if (!move)
        {
            _shell.ChangeDesign(design.CopyItemToGroup(info.Id, target.Id), (Loc.English ? $"Copied {info.Name} to {target.Name}" : $"已将 {info.Name} 复制到「{target.Name}」"));
            return;
        }

        int count = source.Board.IncidentEdgeCount(info.Id);
        if (count > 0)
        {
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                RequestedTheme = ElementTheme.Light,
                Title = (Loc.English ? $"Move {info.Name} to {target.Name}?" : $"移动 {info.Name} 到「{target.Name}」？"),
                Content = (Loc.English ? $"This removes {count} links in {source.Name}. The deployment location stays with the component. To keep the original design, cancel and use Copy." : $"「{source.Name}」中的 {count} 条关联连线将被移除。组件会保留部署位置。若要保留原方案，请取消并使用复制。"),
                PrimaryButtonText = Loc.Pick("移动并移除连线", "Move and remove links"),
                CloseButtonText = Loc.Pick("取消", "Cancel"),
                DefaultButton = ContentDialogButton.Close
            };
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            if (!ReferenceEquals(design, _shell.Design) || _shell.IsPresenting) return;
        }
        var next = design.MoveItemToGroup(info.Id, source.Id, target.Id, allowDisconnect: count > 0);
        if (ReferenceEquals(next, design)) return;
        _lastMove = (_shell.Plan.Id, design, next);
        _shell.ChangeDesign(next, (Loc.English ? $"Moved {info.Name} to {target.Name}" : $"已将 {info.Name} 移至「{target.Name}」"));
    }

    private void UndoMove()
    {
        if (_shell.IsPresenting || _lastMove is not { } move || move.Project != _shell.Plan.Id ||
            !ReferenceEquals(move.After, _shell.Design)) return;
        _lastMove = null;
        _shell.ChangeDesign(move.Before, Loc.Pick("已撤销跨组移动，恢复原有组件、位置和连线", "Move undone. Components, locations and links restored."));
    }

    private static Button CompactIconButton(string glyph, string tooltip)
    {
        var btn = new Button
        {
            Content = Symbol(glyph, 11.5),
            Width = 24,
            Height = 24,
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(0),
            Background = Brush(0xb8ffffff),
            BorderBrush = Brush(0x22163868),
            BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(btn, tooltip);
        ToolTipService.SetToolTip(btn, tooltip);
        return btn;
    }

    private static Button CompactAction(string label, string glyph, Action fn)
    {
        var btn = ActionButton(label, fn, glyph);
        btn.Padding = Loc.English ? new Thickness(5, 4, 5, 4) : new Thickness(9, 4, 9, 4);
        btn.CornerRadius = new CornerRadius(10);
        if (btn.Content is StackPanel row && row.Children.Count == 2)
        {
            ((FontIcon)row.Children[0]).FontSize = 11.5;
            ((TextBlock)row.Children[1]).FontSize = 11.5;
        }
        return btn;
    }

    private sealed class CartItemRow
    {
        private readonly GlobalCartPane _owner;
        private readonly ComponentInfo _info;
        private readonly TextBlock _location;
        private readonly MenuFlyout _menu;
        private readonly MenuFlyoutSubItem _moveSub;
        private readonly MenuFlyoutSubItem _copySub;
        private string _groupId = "";

        public Border Root { get; }

        public CartItemRow(GlobalCartPane owner, ComponentInfo info)
        {
            _owner = owner;
            _info = info;

            var name = Single(info.Name, 12.5, White, true);
            _location = Single("", 10.5, Muted);

            var inspectItem = new MenuFlyoutItem { Text = Loc.Pick("查看依据", "View source"), Icon = Symbol("\uE946", 13) };
            inspectItem.Click += (_, _) => _owner._shell.InspectIn(_info.Id, _groupId);

            _moveSub = new MenuFlyoutSubItem { Text = Loc.Pick("移动到其他分组…", "Move to group…"), Icon = Symbol("\uE8DE", 13) };
            _copySub = new MenuFlyoutSubItem { Text = Loc.Pick("复制到其他分组…", "Copy to group…"), Icon = Symbol("\uE8C8", 13) };

            var removeItem = new MenuFlyoutItem { Text = Loc.Pick("移除", "Remove"), Icon = Symbol("\uE74D", 13) };
            removeItem.Click += (_, _) => _owner._shell.RemoveFromGroup(_groupId, _info.Id);

            _menu = new MenuFlyout
            {
                Placement = FlyoutPlacementMode.BottomEdgeAlignedRight
            };
            _menu.Items.Add(inspectItem);
            _menu.Items.Add(_moveSub);
            _menu.Items.Add(_copySub);
            _menu.Items.Add(new MenuFlyoutSeparator());
            _menu.Items.Add(removeItem);
            _menu.Opening += (_, _) => PopulateTargetGroups();

            var moreBtn = new Button
            {
                Content = Symbol("\uE712", 12, Muted),
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(0),
                Background = Brush(0),
                BorderThickness = new Thickness(0),
                Flyout = _menu,
                VerticalAlignment = VerticalAlignment.Center
            };
            AutomationProperties.SetName(moreBtn, (Loc.English ? $"Actions for {info.Name}" : $"操作 {info.Name}"));
            ToolTipService.SetToolTip(moreBtn, Loc.Pick("组件操作", "Component actions"));

            var infoArea = Columns(8, (0, Mark(info, 24)), (-1, Stack(1, name, _location)));
            infoArea.Tapped += (_, _) => _owner._shell.InspectIn(_info.Id, _groupId);

            var rowGrid = Columns(6, (-1, infoArea), (0, moreBtn));
            Root = new Border
            {
                Background = Brush(0xdcffffff),
                BorderBrush = Brush(0xeeffffff),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(11),
                Padding = new Thickness(8, 7, 8, 7),
                Child = rowGrid
            };
            Root.PointerEntered += (_, _) =>
            {
                Root.Background = Brush(0xf2ffffff);
                Root.BorderBrush = Brush(0x66096ade);
                GlideTo(Root, 2.5f, 0f, 180);
            };
            Root.PointerExited += (_, _) =>
            {
                Root.Background = Brush(0xdcffffff);
                Root.BorderBrush = Brush(0xeeffffff);
                GlideTo(Root, 0f, 0f, 180);
            };
        }

        public void Update(DesignNode node, string groupId)
        {
            _groupId = groupId;
            _location.Text = node.Location == Studio.Unassigned ? Loc.Pick("待分配部署位置", "Unassigned") : Loc.Place(node.Location);
        }

        private void PopulateTargetGroups()
        {
            _moveSub.Items.Clear();
            _copySub.Items.Clear();
            var design = _owner._shell.Design;
            var sourceId = _groupId;
            var others = design.AllGroups().Where(g => g.Id != sourceId).ToArray();
            _moveSub.IsEnabled = others.Length > 0;
            _copySub.IsEnabled = others.Length > 0;
            foreach (var target in others)
            {
                bool duplicate = target.Board.Has(_info.Id);
                MenuFlyoutItem Destination(bool move)
                {
                    var item = new MenuFlyoutItem
                    {
                        Text = duplicate ? (Loc.English ? $"{target.Name} (already added)" : $"{target.Name}（已添加）") : target.Name,
                        IsEnabled = !duplicate
                    };
                    item.Click += async (_, _) => await _owner._shell.RunCommand(
                        () => _owner.TransferAsync(design, _info, sourceId, target, move));
                    return item;
                }
                _moveSub.Items.Add(Destination(true));
                _copySub.Items.Add(Destination(false));
            }
        }
    }
}
