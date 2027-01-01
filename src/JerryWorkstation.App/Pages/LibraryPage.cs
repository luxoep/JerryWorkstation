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
        PlaceholderText = Loc.Pick("搜索技术、适用方向或笔记…", "Search technologies or notes…"),
        CornerRadius = new(15),
        Padding = new(12, 6, 10, 6),
        FontSize = 12.5,
        VerticalAlignment = VerticalAlignment.Center
    };
    private readonly Grid _filters = new() { ColumnSpacing = 5, RowSpacing = 5 };
    private readonly Grid _tiles = new() { RowSpacing = 10, ColumnSpacing = 10 };
    private readonly ScrollViewer _viewer;
    private readonly TextBlock _count = Single("", 12, Muted, true);
    private readonly Dictionary<string, Button> _categories = new();
    private readonly Dictionary<string, (Border Tile, Border Action)> _cards = new();
    private readonly Border _emptySearch;
    private string _category = Loc.Pick("全部", "All");
    private int _columns = 3;
    private string? _styledCategory;
    private string? _renderedCategory;
    private int _renderedColumns;
    private string[] _renderedIds = [];
    private readonly DispatcherTimer _moreRows = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private ComponentInfo[] _results = [];
    private Dictionary<string, string>? _reasons;
    private int _visible;

    internal (int Filter, string Query) BrowseState => (_categories.Keys.ToList().IndexOf(_category), _search.Text);

    public LibraryPage(MainWindow shell, (int Filter, string Query)? state = null) : base(shell)
    {
        _viewer = Scroll(_tiles);
        _moreRows.Tick += (_, _) => AddRows(1);
        Unloaded += (_, _) => _moreRows.Stop();
        Loaded += (_, _) => { if (_visible < _results.Length) _moreRows.Start(); };
        var clearFilter = ActionButton(Loc.Pick("清除筛选", "Clear filters"), () => { _category = Loc.Pick("全部", "All"); _search.Text = ""; Filter(); });
        clearFilter.Padding = new Thickness(12, 6, 12, 6);
        clearFilter.CornerRadius = new CornerRadius(14);
        if (clearFilter.Content is TextBlock cfText) cfText.FontSize = 12.5;
        _emptySearch = Card(Stack(10,
            Txt(Loc.Pick("没有找到相关组件", "No matches"), 17, White, true),
            Txt(Loc.Pick("尝试其他关键词，或切回全部分类。", "Try different keywords or select All."), 13, Muted),
            clearFilter), 20, 18);

        var details = ActionButton(Loc.Pick("项目需求", "Requirements"), Shell.EditDetails, "\uE70F");
        details.Padding = new Thickness(12, 6, 12, 6);
        details.CornerRadius = new CornerRadius(15);
        if (details.Content is StackPanel detailsRow && detailsRow.Children.Count == 2)
        {
            detailsRow.Spacing = 6;
            if (detailsRow.Children[0] is FontIcon di) di.FontSize = 13;
            if (detailsRow.Children[1] is TextBlock dt) dt.FontSize = 12.5;
        }
        var header = Columns(12, (-1, Row(10, Txt(Loc.Pick("技术选型", "Catalog"), 20, White, true), _count)), (220, _search), (0, details));

        foreach (var label in Knowledge.Categories.Prepend(Loc.Pick("按需求", "Suggested")).Prepend(Loc.Pick("全部", "All")))
        {
            var tab = ActionButton(label, () => { _category = label; Filter(); });
            tab.HorizontalAlignment = HorizontalAlignment.Stretch;
            tab.HorizontalContentAlignment = HorizontalAlignment.Center;
            tab.Padding = new Thickness(3, 5, 3, 5);
            tab.CornerRadius = new CornerRadius(12);
            ((TextBlock)tab.Content).FontSize = 12;
            _categories[label] = tab;
            _filters.Children.Add(tab);
        }
        ArrangeFilters(5);
        if (state is { } saved && saved.Filter >= 0 && saved.Filter < _categories.Count)
        {
            _category = _categories.Keys.ElementAt(saved.Filter);
            _search.Text = saved.Query;
        }
        Content = Layout(Stack(10, header, _filters), _viewer, null, 12);
        _search.TextChanged += (_, _) => Filter();
        AutomationProperties.SetName(_search, Loc.Pick("搜索技术、适用方向或笔记", "Search technologies, use cases or notes"));
        SizeChanged += (_, e) =>
        {
            ArrangeFilters(e.NewSize.Width >= (Loc.English ? 950 : 780) ? 10 : 5);
            int cols = e.NewSize.Width >= 1220 ? 4
                : e.NewSize.Width >= 980 ? 3
                : e.NewSize.Width >= 640 ? 2
                : 1;
            if (cols == _columns) return;
            _columns = cols;
            Filter();
        };
    }

    private void ArrangeFilters(int columns)
    {
        if (_filters.ColumnDefinitions.Count == columns) return;
        _filters.RowDefinitions.Clear();
        _filters.ColumnDefinitions.Clear();
        for (int c = 0; c < columns; c++) _filters.ColumnDefinitions.Add(new());
        for (int i = 0; i < _filters.Children.Count; i++)
        {
            if (i % columns == 0) _filters.RowDefinitions.Add(new() { Height = GridLength.Auto });
            Grid.SetColumn((Button)_filters.Children[i], i % columns);
            Grid.SetRow((Button)_filters.Children[i], i / columns);
        }
    }

    private (Border Tile, Border Action) CreateCard(ComponentInfo info)
    {
        var chip = Chip(info.Category, ColorOf(info.Icon));
        chip.Padding = new Thickness(8, 2.5, 8, 2.5);
        chip.CornerRadius = new CornerRadius(10);
        if (chip.Child is TextBlock chipText) chipText.FontSize = 11;

        var top = Columns(10, (0, Mark(info, 32)), (-1, Single(info.Name, 14.5, White, true)), (0, chip));
        var action = new Border();
        var more = ActionButton(Loc.Pick("出处", "Source"), () => Shell.Inspect(info.Id));
        more.Padding = new Thickness(9, 5, 9, 5);
        more.CornerRadius = new CornerRadius(12);
        if (more.Content is TextBlock moreText) moreText.FontSize = 12;
        AutomationProperties.SetName(more, info.Name + Loc.Pick(" 的笔记与出处", " notes and source"));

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
                Shell.ChangeBoard(Studio.Add(Board, info.Id), (Loc.English ? $"Added {info.Name} to {GroupName}" : $"{info.Name} 已加入 {GroupName}"), false);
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
        label.Text = present ? Loc.Pick("已加入", "Added") : GroupName.Length > 7 ? Loc.Pick("加入购物车", "Add to cart") : (Loc.English ? $"Add to {GroupName}" : $"加入 {GroupName}");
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
        AutomationProperties.SetName(btn, present ? info.Name + Loc.Pick(" 已加入，点击定位购物车", " added. View cart") : (Loc.English ? $"Add {info.Name} to {GroupName}" : $"将 {info.Name} 加入 {GroupName}"));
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
            ToolTipService.SetToolTip(pair.Tile, _reasons is not null ? Loc.Pick("工作台建议 · ", "Suggestion · ") + _reasons[item.Id] : null);
            _tiles.Children.Add(pair.Tile);
        }
        if (_visible >= _results.Length) _moreRows.Stop();
        else if (!_moreRows.IsEnabled) _moreRows.Start();
    }

    private void Filter(bool reset = true)
    {
        string query = _search.Text.Trim();
        Dictionary<string, string>? candidates = _category == Loc.Pick("按需求", "Suggested")
            ? Studio.Candidates(Shell.Plan).ToDictionary(x => x.Info.Id, x => x.Reason)
            : null;
        string? filter = candidates != null || _category == Loc.Pick("全部", "All") ? null : _category;
        var items = Knowledge.Search(query, filter).Where(t => candidates == null || candidates.ContainsKey(t.Id)).ToArray();

        string countText = (Loc.English ? $"{items.Length} results" : $"{items.Length} 项技术");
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
                    ToolTipService.SetToolTip(pair.Tile, Loc.Pick("工作台建议 · ", "Suggestion · ") + candidates[item.Id]);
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
