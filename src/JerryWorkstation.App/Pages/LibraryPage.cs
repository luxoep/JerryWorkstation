using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using JerryWorkstation.App.Services;
using JerryWorkstation.Core;
using static JerryWorkstation.App.Pages.Ui;
using static JerryWorkstation.App.Services.Visuals;

namespace JerryWorkstation.App.Pages;

internal sealed class LibraryPage : StudioPage
{
    private readonly TextBox _search = new()
    {
        PlaceholderText = "搜索技术、适用方向或笔记…",
        CornerRadius = new(15),
        Padding = new(12, 6, 10, 6),
        FontSize = 12.5,
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly Grid _tiles = new() { RowSpacing = 10, ColumnSpacing = 10 };
    private readonly ScrollViewer _viewer;
    private readonly TextBlock _count = Single("", 12, Muted, true);
    private readonly Dictionary<string, Button> _categories = new();
    private readonly Dictionary<string, (Border Tile, Border Action)> _cards = new();
    private readonly Border _emptySearch;
    private string _category = "全部";
    private int _columns = 3;
    private string? _styledCategory;
    private string? _renderedCategory;
    private int _renderedColumns;
    private string[] _renderedIds = [];
    private readonly DispatcherTimer _moreRows = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private ComponentInfo[] _results = [];
    private Dictionary<string, string>? _reasons;
    private int _visible;

    public LibraryPage(MainWindow shell) : base(shell)
    {
        _viewer = Scroll(_tiles);
        _moreRows.Tick += (_, _) => AddRows(1);
        Unloaded += (_, _) => _moreRows.Stop();
        Loaded += (_, _) => { if (_visible < _results.Length) _moreRows.Start(); };
        var clearFilter = ActionButton("清除筛选", () => { _category = "全部"; _search.Text = ""; Filter(); });
        clearFilter.Padding = new Thickness(12, 6, 12, 6);
        clearFilter.CornerRadius = new CornerRadius(14);
        if (clearFilter.Content is TextBlock cfText) cfText.FontSize = 12.5;
        _emptySearch = Card(Stack(10,
            Txt("没有找到相关组件", 17, White, true),
            Txt("尝试其他关键词，或切回全部分类。", 13, Muted),
            clearFilter), 20, 18);

        var details = ActionButton("项目需求", Shell.EditDetails, "\uE70F");
        details.Padding = new Thickness(12, 6, 12, 6);
        details.CornerRadius = new CornerRadius(15);
        if (details.Content is StackPanel detailsRow && detailsRow.Children.Count == 2)
        {
            detailsRow.Spacing = 6;
            if (detailsRow.Children[0] is FontIcon di) di.FontSize = 13;
            if (detailsRow.Children[1] is TextBlock dt) dt.FontSize = 12.5;
        }
        var header = Columns(12, (-1, Row(10, Txt("技术选型", 20, White, true), _count)), (220, _search), (0, details));

        var tabs = Row(6);
        foreach (var label in Knowledge.All.Select(t => t.Category).Distinct().Prepend("按需求").Prepend("全部"))
        {
            var tab = ActionButton(label, () => { _category = label; Filter(); });
            tab.Padding = new Thickness(11, 5, 11, 5);
            tab.CornerRadius = new CornerRadius(12);
            if (tab.Content is TextBlock tb) tb.FontSize = 12;
            _categories[label] = tab;
            tabs.Children.Add(tab);
        }
        var row = Columns(10, (0, tabs), (-1, new Border()), (0, Txt("来源  ·  Jerry 开发笔记", 11.5, Muted)));
        Content = Layout(Stack(11, header, row), _viewer, null, 13);
        _search.TextChanged += (_, _) => Filter();
        AutomationProperties.SetName(_search, "搜索技术、适用方向或笔记");
        SizeChanged += (_, e) =>
        {
            int cols = e.NewSize.Width >= 1220 ? 4
                : e.NewSize.Width >= 980 ? 3
                : e.NewSize.Width >= 640 ? 2
                : 1;
            if (cols == _columns) return;
            _columns = cols;
            Filter();
        };
    }

    private (Border Tile, Border Action) CreateCard(ComponentInfo info)
    {
        var chip = Chip(info.Category, ColorOf(info.Icon));
        chip.Padding = new Thickness(8, 2.5, 8, 2.5);
        chip.CornerRadius = new CornerRadius(10);
        if (chip.Child is TextBlock chipText) chipText.FontSize = 11;

        var top = Columns(10, (0, Mark(info, 32)), (-1, Single(info.Name, 14.5, White, true)), (0, chip));
        var action = new Border();
        var more = ActionButton("出处", () => Shell.Inspect(info.Id));
        more.Padding = new Thickness(9, 5, 9, 5);
        more.CornerRadius = new CornerRadius(12);
        if (more.Content is TextBlock moreText) moreText.FontSize = 12;
        AutomationProperties.SetName(more, info.Name + " 的笔记与出处");

        var direction = Txt(info.Direction, 12.5, 0xff425672);
        direction.MinHeight = 36;
        var tile = Card(Stack(10, top, direction, Columns(6, (0, more), (-1, new Border()), (0, action))), 13, 15, 0xbaffffff);
        tile.PointerEntered += (_, _) =>
        {
            tile.Background = Brush(0xeaffffff);
            tile.BorderBrush = Brush(0xff9bc5f8);
            Visuals.GlideTo(tile, 0f, -3f, 200, Animate);
        };
        tile.PointerExited += (_, _) =>
        {
            tile.Background = Brush(0xbaffffff);
            tile.BorderBrush = Brush(0xeeffffff);
            Visuals.GlideTo(tile, 0f, 0f, 220, Animate);
        };
        return (tile, action);
    }

    private void UpdateAction(ComponentInfo info, Border container)
    {
        bool present = Board.Has(info.Id);
        string state = present ? "added" : "add:" + GroupName;
        if (container.Tag is string prior && prior == state) return;
        container.Tag = state;

        if (container.Child is not Button btn)
        {
            btn = ActionButton("", () =>
            {
                if (Board.Has(info.Id)) { Shell.FocusGlobalCart(); return; }
                Shell.ChangeBoard(Studio.Add(Board, info.Id), $"{info.Name} 已加入 {GroupName}", false);
                UpdateAction(info, container);
            }, "\uE710", true);
            btn.Padding = new Thickness(10, 5, 10, 5);
            btn.CornerRadius = new CornerRadius(12);
            var initRow = (StackPanel)btn.Content;
            initRow.Spacing = 5;
            ((FontIcon)initRow.Children[0]).FontSize = 12;
            ((TextBlock)initRow.Children[1]).FontSize = 12;
            container.Child = btn;
        }

        bool primary = !present;
        var brush = Brush(primary ? 0xffffffff : White);
        var row = (StackPanel)btn.Content;
        var icon = (FontIcon)row.Children[0];
        var label = (TextBlock)row.Children[1];

        icon.Glyph = present ? "\uE73E" : "\uE710";
        icon.Foreground = brush;
        label.Text = present ? "已加入" : GroupName.Length > 7 ? "加入购物车" : $"加入 {GroupName}";
        label.Foreground = brush;

        btn.Background = Brush(primary ? 0xff0c70e6 : 0xa9ffffff);
        btn.BorderBrush = Brush(primary ? 0x101255aeu : 0x24163868u);
        if (primary)
        {
            btn.Resources["ButtonBackgroundPointerOver"] = Brush(0xff0059c3);
            btn.Resources["ButtonBackgroundPressed"] = Brush(0xff0051b6);
        }
        else
        {
            btn.Resources.Remove("ButtonBackgroundPointerOver");
            btn.Resources.Remove("ButtonBackgroundPressed");
        }
        AutomationProperties.SetName(btn, present ? info.Name + " 已加入，点击定位购物车" : $"将 {info.Name} 加入 {GroupName}");
    }

    // Fill the first screen synchronously. Spread creation of offscreen rows over
    // subsequent frames and discard the unfinished queue on any filter change.
    private void AddRows(int rows)
    {
        int limit = Math.Min(_results.Length, _visible + rows * _columns);
        while (_visible < limit)
        {
            int i = _visible++;
            if (i % _columns == 0) _tiles.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var item = _results[i];
            if (!_cards.TryGetValue(item.Id, out var pair)) _cards[item.Id] = pair = CreateCard(item);
            UpdateAction(item, pair.Action);
            Grid.SetRow(pair.Tile, i / _columns);
            Grid.SetColumn(pair.Tile, i % _columns);
            ToolTipService.SetToolTip(pair.Tile, _reasons is not null ? "工作台建议 · " + _reasons[item.Id] : null);
            _tiles.Children.Add(pair.Tile);
        }
        if (_visible >= _results.Length) _moreRows.Stop();
        else if (!_moreRows.IsEnabled) _moreRows.Start();
    }

    private void Filter(bool reset = true)
    {
        string query = _search.Text.Trim();
        Dictionary<string, string>? candidates = _category == "按需求"
            ? Studio.Candidates(Shell.Plan).ToDictionary(x => x.Info.Id, x => x.Reason)
            : null;
        var items = Knowledge.All.Where(t => (_category == "全部" || t.Category == _category || (candidates != null && candidates.ContainsKey(t.Id)))
            && string.Join(" ", t.Name, t.Direction, t.ArticleTitle, t.Guidance, t.Category).Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();

        string countText = $"{items.Length} 项技术";
        if (_count.Text != countText) _count.Text = countText;

        if (_styledCategory != _category)
        {
            _styledCategory = _category;
            foreach (var (key, tab) in _categories)
            {
                bool selected = key == _category;
                tab.Background = Brush(selected ? 0xff0c70e6u : 0x72ffffffu);
                tab.BorderBrush = Brush(selected ? 0x101255aeu : 0x62ffffffu);
                ((TextBlock)tab.Content).Foreground = Brush(selected ? 0xffffffffu : Muted);
                tab.Resources["ButtonBackgroundPointerOver"] = Brush(selected ? 0xff0059c3u : 0xd6ffffffu);
                tab.Resources["ButtonBackgroundPressed"] = Brush(selected ? 0xff0051b6u : 0xb8ffffffu);
                tab.Resources["ButtonBorderBrushPointerOver"] = Brush(selected ? 0x101255aeu : 0xff9bc5f8u);
                tab.Resources["ButtonBorderBrushPressed"] = Brush(selected ? 0x101255aeu : 0xff79aaffu);
                tab.Resources["ButtonForegroundPointerOver"] = Brush(selected ? 0xffffffffu : White);
                tab.Resources["ButtonForegroundPressed"] = Brush(selected ? 0xffffffffu : White);
            }
        }

        bool wasInitialized = _renderedCategory is not null;
        bool categoryChanged = _renderedCategory != _category;
        bool idsChanged = !items.Select(x => x.Id).SequenceEqual(_renderedIds);
        bool layoutChanged = _columns != _renderedColumns
            || categoryChanged
            || _tiles.Children.Count == 0
            || idsChanged;

        _results = items;
        _reasons = candidates;
        if (layoutChanged)
        {
            _moreRows.Stop();
            _visible = 0;
            _tiles.Children.Clear();
            _tiles.RowDefinitions.Clear();
            _tiles.ColumnDefinitions.Clear();
            if (items.Length == 0)
            {
                _tiles.Children.Add(_emptySearch);
            }
            else
            {
                for (int c = 0; c < _columns; c++) _tiles.ColumnDefinitions.Add(new ColumnDefinition());
                AddRows(4);
            }
            _renderedCategory = _category;
            _renderedColumns = _columns;
            _renderedIds = Array.ConvertAll(items, x => x.Id);
        }
        else
        {
            foreach (var item in items.Take(_visible))
            {
                var pair = _cards[item.Id];
                UpdateAction(item, pair.Action);
                if (candidates is not null)
                    ToolTipService.SetToolTip(pair.Tile, "工作台建议 · " + candidates[item.Id]);
            }
        }

        if (wasInitialized && (categoryChanged || (reset && idsChanged)))
        {
            _viewer.ChangeView(null, 0, null, true);
            Visuals.Reveal(items.Length == 0 ? _emptySearch : _tiles, 0f, 10f, 240);
        }
    }
    protected override void Refresh() => Filter(false);
}
