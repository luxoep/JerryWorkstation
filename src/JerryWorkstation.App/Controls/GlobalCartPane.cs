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
    private readonly StackPanel _groupsPanel = Row(6);
    private readonly List<Button> _groupPills = [];
    private readonly TextBlock _emptyBanner;
    private readonly StackPanel _itemsPanel = Stack(6);
    private readonly Dictionary<string, CartItemRow> _rowPool = new();
    private readonly TextBlock _reqSummary = Single("", 11.5, Muted);
    private readonly Button _reviewBtn;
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

    internal GlobalCartPane(MainWindow shell)
    {
        _shell = shell;
        Width = 278;

        _totalText = Single("0 项", 11, Aqua, true);
        _totalBadge = new Border
        {
            Background = Brush(0x1c0866c5),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(7, 2, 7, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _totalText
        };

        var collapseBtn = Round("\uE76C", "收起购物车", () => _shell.SetGlobalCartOpen(false));
        collapseBtn.Width = collapseBtn.Height = 24;
        collapseBtn.CornerRadius = new CornerRadius(12);
        collapseBtn.Content = Symbol("\uE76C", 11);

        var header = Columns(6,
            (0, Symbol("\uE7BF", 14, Aqua)),
            (-1, Single("全局购物车", 14, White, true)),
            (0, _totalBadge),
            (0, collapseBtn));

        _addGroupBtn = CompactIconButton("\uE710", "新建分组");
        _addGroupBtn.Click += (_, _) => ShowNameFlyout(_addGroupBtn, "新建方案分组", "", "例如：内网 Web 方案", name =>
        {
            if (_shell.Design.AllGroups().Any(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)))
                return "已存在同名分组。";
            _shell.ChangeDesign(_shell.Design.AddGroup(name), $"已新建分组「{name}」");
            return null;
        });

        _manageGroupBtn = CompactIconButton("\uE712", "管理当前分组");

        _renameItem = new MenuFlyoutItem { Text = "重命名…", Icon = Symbol("\uE8AC", 13) };
        _duplicateItem = new MenuFlyoutItem { Text = "复制为新分组…", Icon = Symbol("\uE8C8", 13) };
        _deleteItem = new MenuFlyoutItem { Text = "删除此分组", Icon = Symbol("\uE74D", 13) };

        _renameItem.Click += (_, _) =>
        {
            var group = _shell.Design.ActiveGroup();
            DispatcherQueue.TryEnqueue(() => ShowNameFlyout(_manageGroupBtn, $"重命名「{group.Name}」", group.Name, "输入分组名称", name =>
            {
                if (_shell.Design.AllGroups().Any(g => g.Id != group.Id && string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)))
                    return "已存在同名分组。";
                _shell.ChangeDesign(_shell.Design.RenameGroup(group.Id, name), $"已重命名为「{name}」");
                return null;
            }));
        };
        _duplicateItem.Click += (_, _) =>
        {
            var group = _shell.Design.ActiveGroup();
            var suffix = " 副本";
            var suggested = group.Name.Length + suffix.Length <= 30
                ? group.Name + suffix
                : group.Name[..(30 - suffix.Length)] + suffix;
            DispatcherQueue.TryEnqueue(() => ShowNameFlyout(_manageGroupBtn, "复制为新分组", suggested, "输入新分组名称", name =>
            {
                if (_shell.Design.AllGroups().Any(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)))
                    return "已存在同名分组。";
                _shell.ChangeDesign(_shell.Design.DuplicateGroup(group.Id, name), $"已复制为「{name}」");
                return null;
            }));
        };
        _deleteItem.Click += async (_, _) => await ConfirmDeleteActiveGroupAsync();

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
            _renameItem.Text = $"重命名「{active.Name}」…";
            _deleteItem.IsEnabled = groups.Length > 1;
        };

        _manageGroupBtn.Flyout = groupMenu;

        var groupBarHeader = Columns(6,
            (-1, Single("方案分组", 11.5, Muted, true)),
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

        _emptyBanner = Txt("当前分组暂无组件，可在左侧浏览适用方向后加入。", 12, Muted);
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

        var editReqBtn = CompactIconButton("\uE70F", "编辑项目需求");
        editReqBtn.Click += (_, _) => _shell.EditDetails();

        _reviewLabel = Single("0 项核对", 11, Muted, true);
        _reviewFlyout = new Flyout
        {
            Placement = FlyoutPlacementMode.TopEdgeAlignedLeft,
            Content = new StackPanel
            {
                Spacing = 8,
                MaxWidth = 280,
                Children = { Single("工作台核对项", 13, White, true), _reviewList }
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
        AutomationProperties.SetName(_reviewBtn, "工作台核对项");

        var canvasBtn = CompactAction("画布", "\uE71B", () => _shell.Go(Section.Canvas));
        var compareBtn = CompactAction("对比", "\uE8AB", () => _shell.Go(Section.Compare));

        var footer = Stack(8,
            Line(),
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

        _totalText.Text = $"{total} 项";
        SyncGroupPills(groups, active.Id);
        SyncItems(plan, design, groups, active);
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
                _shell.ChangeDesign(_shell.Design.SelectGroup(id), $"已切换至「{target.Name}」");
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
            AutomationProperties.SetName(pill, $"{group.Name}，{group.Board.Nodes.Length} 项");
        }
    }

    private void SyncItems(ProjectPlan plan, WorkspaceDesign design, PlanGroup[] groups, PlanGroup active)
    {
        var nodes = active.Board.Nodes;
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

        foreach (var node in nodes)
        {
            if (!_rowPool.TryGetValue(node.Id, out var row))
            {
                row = new CartItemRow(this, Studio.Info(node.Id));
                _rowPool[node.Id] = row;
            }
            row.Update(node, active.Id, groups);
            if (orderChanged) _itemsPanel.Children.Add(row.Root);
            if (isSameGroupUpdate && previousIds is not null && !previousIds.Contains(node.Id))
                Visuals.Reveal(row.Root, 14f, 0f, 240);
        }

        if (groupChanged)
            Visuals.Reveal(nodes.Length > 0 ? (UIElement)_itemsPanel : _emptyBanner, groupDir * 16f, 0f, 240);
    }

    private void SyncFooter(ProjectPlan plan, DesignBoard board)
    {
        var parts = new List<string>(5)
        {
            $"{plan.Users} 人",
            plan.Intranet ? "内网" : "外网",
            plan.WindowsServer ? "Windows Server" : "非 WinSrv"
        };
        if (plan.Mobile) parts.Add("手机");
        if (plan.Offline) parts.Add("离线");
        if (plan.Realtime) parts.Add("实时");
        var full = string.Join(" · ", parts);
        _reqSummary.Text = $"{plan.Users} 人 · {(plan.Intranet ? "内网" : "外网")} · {(plan.WindowsServer ? "Windows Server" : "容器/跨平台")}";
        ToolTipService.SetToolTip(_reqSummary, full);

        var checks = Studio.Review(board, plan).ToArray();
        bool hasWarnings = checks.Length > 0 && board.Nodes.Length > 0;
        var icon = (FontIcon)((StackPanel)_reviewBtn.Content).Children[0];
        uint accent = hasWarnings ? 0xff994f09u : Muted;
        icon.Foreground = Brush(accent);
        _reviewLabel.Foreground = Brush(accent);
        _reviewLabel.Text = board.Nodes.Length == 0 ? "核对项" : $"{checks.Length} 项核对";
        _reviewBtn.Background = Brush(hasWarnings ? 0x1a994f09u : 0x99ffffffu);
        _reviewBtn.BorderBrush = Brush(hasWarnings ? 0x40994f09u : 0x22163868u);

        _reviewList.Children.Clear();
        if (checks.Length == 0)
        {
            _reviewList.Children.Add(Txt("当前未触发待核对项。上线前仍需实测环境与兼容性。", 12, Muted));
        }
        else
        {
            foreach (var check in checks)
                _reviewList.Children.Add(Txt("• " + check, 12, White));
        }
        ToolTipService.SetToolTip(_reviewBtn, checks.Length == 0 ? "当前无待核对项" : string.Join("\n", checks));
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

        void Submit()
        {
            var trimmed = input.Text.Trim();
            if (trimmed.Length == 0)
            {
                error.Text = "请输入分组名称。";
                error.Visibility = Visibility.Visible;
                return;
            }
            var message = onCommit(trimmed);
            if (message is not null)
            {
                error.Text = message;
                error.Visibility = Visibility.Visible;
                return;
            }
            flyout.Hide();
        }

        var confirm = ActionButton("确认", Submit, primary: true);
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
        var groups = _shell.Design.AllGroups();
        var active = _shell.Design.ActiveGroup();
        if (groups.Length <= 1) return;

        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            RequestedTheme = ElementTheme.Light,
            Title = $"删除分组「{active.Name}」？",
            Content = $"将删除该分组及其中的 {active.Board.Nodes.Length} 个组件和关联连线。",
            PrimaryButtonText = "删除分组",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Close
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var latest = _shell.Design;
        if (latest.AllGroups().Length <= 1) return;
        _shell.ChangeDesign(latest.RemoveGroup(active.Id), $"已删除分组「{active.Name}」");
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
        btn.Padding = new Thickness(9, 4, 9, 4);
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
        private PlanGroup[] _groups = [];

        public Border Root { get; }

        public CartItemRow(GlobalCartPane owner, ComponentInfo info)
        {
            _owner = owner;
            _info = info;

            var name = Single(info.Name, 12.5, White, true);
            _location = Single("", 10.5, Muted);

            var inspectItem = new MenuFlyoutItem { Text = "查看依据", Icon = Symbol("\uE946", 13) };
            inspectItem.Click += (_, _) => _owner._shell.InspectIn(_info.Id, _groupId);

            _moveSub = new MenuFlyoutSubItem { Text = "移动到其他分组…", Icon = Symbol("\uE8DE", 13) };
            _copySub = new MenuFlyoutSubItem { Text = "复制到其他分组…", Icon = Symbol("\uE8C8", 13) };

            var removeItem = new MenuFlyoutItem { Text = "移除", Icon = Symbol("\uE74D", 13) };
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
            AutomationProperties.SetName(moreBtn, $"操作 {info.Name}");
            ToolTipService.SetToolTip(moreBtn, "组件操作");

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

        public void Update(DesignNode node, string groupId, PlanGroup[] groups)
        {
            _groupId = groupId;
            _groups = groups;
            _location.Text = node.Location == Studio.Unassigned ? "待分配部署位置" : node.Location;
        }

        private void PopulateTargetGroups()
        {
            _moveSub.Items.Clear();
            _copySub.Items.Clear();
            var others = _groups.Where(g => g.Id != _groupId).ToArray();
            _moveSub.IsEnabled = others.Length > 0;
            _copySub.IsEnabled = others.Length > 0;
            foreach (var target in others)
            {
                var targetId = target.Id;
                var targetName = target.Name;
                var moveTarget = new MenuFlyoutItem { Text = targetName };
                moveTarget.Click += (_, _) =>
                    _owner._shell.ChangeDesign(
                        _owner._shell.Design.MoveItemToGroup(_info.Id, _groupId, targetId),
                        $"已将 {_info.Name} 移至「{targetName}」");
                _moveSub.Items.Add(moveTarget);

                var copyTarget = new MenuFlyoutItem { Text = targetName };
                copyTarget.Click += (_, _) =>
                    _owner._shell.ChangeDesign(
                        _owner._shell.Design.CopyItemToGroup(_info.Id, targetId),
                        $"已将 {_info.Name} 复制到「{targetName}」");
                _copySub.Items.Add(copyTarget);
            }
        }
    }
}
