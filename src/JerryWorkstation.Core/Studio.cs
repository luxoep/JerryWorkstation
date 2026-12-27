namespace JerryWorkstation.Core;

public sealed record DesignNode(string Id, double X, double Y, string Location);
public sealed record DesignEdge(string From, string To, string Label = "");
public sealed record DesignBoard(DesignNode[] Nodes, DesignEdge[] Edges)
{
    public static DesignBoard Empty => new([], []);
    public bool Has(string id) => Nodes.Any(n => n.Id == id);
    public int IncidentEdgeCount(string id) => Edges.Count(e => e.From == id || e.To == id);
    public DesignBoard Snapshot() => new([.. Nodes], [.. Edges]);
}

public sealed record PlanGroup(string Id, string Name, DesignBoard Board)
{
    public PlanGroup Snapshot() => this with { Board = Board.Snapshot() };
}

public sealed record WorkspaceDesign(
    DesignBoard A,
    DesignBoard B,
    bool EditingB,
    PlanGroup[]? Groups = null,
    string? ActiveGroupId = null,
    string? ComparisonLeftId = null,
    string? ComparisonRightId = null)
{
    public const int MaxGroups = 12;
    public bool CanAddGroup() => AllGroups().Length < MaxGroups;

    public PlanGroup[] AllGroups() =>
        Groups is { Length: > 0 }
            ? Groups
            : [new PlanGroup("a", "方案 A", A), new PlanGroup("b", "方案 B", B)];

    public PlanGroup ActiveGroup() =>
        Groups is { Length: > 0 }
            ? Groups.FirstOrDefault(g => g.Id == ActiveGroupId) ?? Groups[0]
            : (EditingB ? new PlanGroup("b", "方案 B", B) : new PlanGroup("a", "方案 A", A));

    public DesignBoard Active() => ActiveGroup().Board;

    public PlanGroup? FindGroup(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        var groups = AllGroups();
        var exact = groups.FirstOrDefault(g => g.Id == id);
        if (exact is not null) return exact;
        if (id == "A") return groups.FirstOrDefault(g => g.Id == "a") ?? (groups.Length > 0 ? groups[0] : null);
        if (id == "B") return groups.FirstOrDefault(g => g.Id == "b") ?? (groups.Length > 1 ? groups[1] : null);
        return null;
    }

    public int TotalComponents() => AllGroups().Sum(g => g.Board.Nodes.Length);

    // The active editing group is independent of the ordered comparison.
    // Missing IDs in earlier documents select the first two populated groups
    // (legacy A/B projects keep their original order). Explicit empty groups
    // are valid selections. Never compare a group with itself.
    public (PlanGroup Left, PlanGroup? Right) Comparison()
    {
        var groups = AllGroups();
        if (groups.Length == 1) return (groups[0], null);
        var left = groups.FirstOrDefault(g => g.Id == ComparisonLeftId);
        var right = groups.FirstOrDefault(g => g.Id == ComparisonRightId);
        if (left == right) right = null;
        PlanGroup Other(PlanGroup? keep) =>
            (Groups is null ? null : groups.FirstOrDefault(g => g.Id != keep?.Id && g.Board.Nodes.Length != 0))
            ?? groups.First(g => g.Id != keep?.Id);
        left ??= Other(right);
        right ??= Other(left);
        return (left, right);
    }

    public WorkspaceDesign SelectComparison(string groupId, bool leftSide)
    {
        var (left, right) = Comparison();
        if (right is null) throw new InvalidOperationException("对比需要两个方案分组。");
        if (!AllGroups().Any(g => g.Id == groupId)) throw new ArgumentException("找不到对比方案。", nameof(groupId));
        if (groupId == (leftSide ? left.Id : right.Id)) return this;
        // Selecting the other column performs a swap, including for old A/B data.
        return this with
        {
            ComparisonLeftId = leftSide ? groupId : groupId == left.Id ? right.Id : left.Id,
            ComparisonRightId = !leftSide ? groupId : groupId == right.Id ? left.Id : right.Id
        };
    }

    private WorkspaceDesign FromGroups(PlanGroup[] groups, string activeId)
    {
        if (groups.Length < 1) throw new InvalidOperationException("至少保留一个方案分组。");
        var resolvedActiveId = groups.Any(g => g.Id == activeId) ? activeId : groups[0].Id;
        var design = this with
        {
            A = groups[0].Board,
            B = groups.Length > 1 ? groups[1].Board : DesignBoard.Empty,
            EditingB = groups.Length > 1 && resolvedActiveId == groups[1].Id,
            Groups = groups,
            ActiveGroupId = resolvedActiveId
        };
        if (ComparisonLeftId is null && ComparisonRightId is null) return design;
        var (left, right) = design.Comparison();
        return design with { ComparisonLeftId = right is null ? null : left.Id, ComparisonRightId = right?.Id };
    }

    private static string ValidateGroupName(string? name)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length is < 1 or > 30 || trimmed.Any(char.IsControl))
            throw new ArgumentException("方案名称需为 1 至 30 个字符，且不能含有控制字符。", nameof(name));
        return trimmed;
    }

    public WorkspaceDesign WithActive(DesignBoard board)
    {
        if (Groups is null)
            return EditingB ? this with { B = board } : this with { A = board };
        var active = ActiveGroup();
        var next = AllGroups().Select(g => g.Id == active.Id ? g with { Board = board } : g).ToArray();
        return FromGroups(next, active.Id);
    }

    public WorkspaceDesign SelectGroup(string id)
    {
        if (Groups is null)
        {
            if (id is "a" or "A") return this with { EditingB = false };
            if (id is "b" or "B") return this with { EditingB = true };
        }
        var groups = AllGroups();
        var match = FindGroup(id);
        return match is not null ? FromGroups(groups, match.Id) : this;
    }

    public WorkspaceDesign AddGroup(string name) => AppendGroup(name, DesignBoard.Empty);

    private WorkspaceDesign AppendGroup(string name, DesignBoard board)
    {
        var trimmed = ValidateGroupName(name);
        var groups = AllGroups();
        if (groups.Length >= MaxGroups)
            throw new InvalidOperationException($"最多支持 {MaxGroups} 个方案分组。请先删除不再使用的分组。");
        string id;
        do
        {
            id = "g-" + Guid.NewGuid().ToString("N")[..8];
        }
        while (groups.Any(g => g.Id == id));
        PlanGroup[] next = [.. groups, new PlanGroup(id, trimmed, board)];
        return FromGroups(next, id);
    }

    public WorkspaceDesign RenameGroup(string id, string newName)
    {
        var trimmed = ValidateGroupName(newName);
        var groups = AllGroups();
        var target = FindGroup(id) ?? throw new ArgumentException("找不到指定的方案分组。", nameof(id));
        var next = groups.Select(g => g.Id == target.Id ? g with { Name = trimmed } : g).ToArray();
        return FromGroups(next, ActiveGroup().Id);
    }

    public WorkspaceDesign DuplicateGroup(string sourceId, string newName)
    {
        var source = FindGroup(sourceId) ?? throw new ArgumentException("找不到源方案分组。", nameof(sourceId));
        return AppendGroup(newName, source.Board.Snapshot());
    }

    public WorkspaceDesign RemoveGroup(string id)
    {
        var groups = AllGroups();
        if (groups.Length <= 1)
            throw new InvalidOperationException("至少保留一个方案分组。");
        var target = FindGroup(id) ?? throw new ArgumentException("找不到指定的方案分组。", nameof(id));
        var remaining = groups.Where(g => g.Id != target.Id).ToArray();
        var currentActive = ActiveGroup().Id;
        var nextActive = currentActive == target.Id ? remaining[0].Id : currentActive;
        return FromGroups(remaining, nextActive);
    }

    public WorkspaceDesign CopyGroupAcross(string sourceId, string targetId)
    {
        if (sourceId == targetId) return this;
        var groups = AllGroups();
        var source = FindGroup(sourceId) ?? throw new ArgumentException("找不到源方案分组。", nameof(sourceId));
        var target = FindGroup(targetId) ?? throw new ArgumentException("找不到目标方案分组。", nameof(targetId));
        if (source.Id == target.Id) return this;
        var next = groups.Select(g => g.Id == target.Id ? g with { Board = source.Board.Snapshot() } : g).ToArray();
        return FromGroups(next, ActiveGroup().Id);
    }

    public WorkspaceDesign CopyItemToGroup(string techId, string targetGroupId)
    {
        var groups = AllGroups();
        var target = FindGroup(targetGroupId) ?? throw new ArgumentException("找不到目标方案分组。", nameof(targetGroupId));
        if (target.Board.Has(techId)) return this;
        var nextBoard = Studio.Add(target.Board, techId);
        var next = groups.Select(g => g.Id == target.Id ? g with { Board = nextBoard } : g).ToArray();
        return FromGroups(next, ActiveGroup().Id);
    }

    public WorkspaceDesign MoveItemToGroup(string techId, string fromGroupId, string targetGroupId,
        bool allowDisconnect = false)
    {
        if (fromGroupId == targetGroupId) return this;
        var groups = AllGroups();
        var from = FindGroup(fromGroupId) ?? throw new ArgumentException("找不到源方案分组。", nameof(fromGroupId));
        var target = FindGroup(targetGroupId) ?? throw new ArgumentException("找不到目标方案分组。", nameof(targetGroupId));
        if (from.Id == target.Id || target.Board.Has(techId)) return this;
        var sourceNode = from.Board.Nodes.FirstOrDefault(n => n.Id == techId);
        if (sourceNode is null) return this;
        // A target duplicate or a cancelled prompt must leave both boards intact.
        if (!allowDisconnect && from.Board.IncidentEdgeCount(techId) > 0) return this;

        var nextFrom = Studio.Remove(from.Board, techId);
        var nextTarget = Studio.Add(target.Board, techId);
        if (sourceNode.Location != Studio.Unassigned)
            nextTarget = Studio.Assign(nextTarget, techId, sourceNode.Location);

        var next = groups.Select(g =>
        {
            if (g.Id == from.Id) return g with { Board = nextFrom };
            if (g.Id == target.Id) return g with { Board = nextTarget };
            return g;
        }).ToArray();
        return FromGroups(next, ActiveGroup().Id);
    }

    public WorkspaceDesign CopyAcross()
    {
        if (Groups is null)
            return EditingB ? this with { A = B.Snapshot() } : this with { B = A.Snapshot() };
        var active = ActiveGroup();
        if (Groups.Length >= 2)
        {
            var other = Groups.First(g => g.Id != active.Id);
            return CopyGroupAcross(active.Id, other.Id);
        }
        const string suffix = " 副本";
        var baseName = active.Name.Length + suffix.Length > 30
            ? active.Name[..(30 - suffix.Length)].TrimEnd()
            : active.Name;
        return DuplicateGroup(active.Id, baseName + suffix);
    }

    public WorkspaceDesign Snapshot() => this with
    {
        A = A.Snapshot(),
        B = B.Snapshot(),
        Groups = Groups?.Select(g => g.Snapshot()).ToArray()
    };
}

public static class Studio
{
    public const string Unassigned = "待分配";
    public static ProjectPlan New(string name = "未命名项目") =>
        new()
        {
            Name = name,
            Design = new(DesignBoard.Empty, DesignBoard.Empty, false, [new PlanGroup("g1", "默认方案", DesignBoard.Empty)], "g1")
        };

    public static ComponentInfo Info(string id)
    {
        if (Knowledge.TryGet(id, out var component)) return component!;
        foreach (var layer in Enum.GetValues<Layer>())
        {
            var prior = Catalog.Options(layer).FirstOrDefault(t => t.Id == id);
            if (prior != null)
                return new(id, prior.Name, Catalog.Label(layer), "旧方案保留项", "当前知识库未收录，不作为推荐依据。", "", "", layer.ToString(), Unassigned);
        }
        throw new InvalidDataException("未知的组件标识。");
    }

    // Null Design marks a pre-cart document. An empty new cart is intentionally empty.
    public static ProjectPlan Upgrade(ProjectPlan plan)
    {
        if (plan.Design is { } design)
        {
            var normA = Normalize(design.A);
            var normB = Normalize(design.B);
            Check(normA);
            Check(normB);

            PlanGroup[]? normalizedGroups = design.Groups;
            bool groupsChanged = false;
            if (design.Groups is { } groups)
            {
                if (groups.Length == 0)
                    throw new InvalidDataException("项目缺少方案分组。");
                var groupIds = new HashSet<string>();
                normalizedGroups = new PlanGroup[groups.Length];
                for (int i = 0; i < groups.Length; i++)
                {
                    var g = groups[i];
                    if (g is null || string.IsNullOrWhiteSpace(g.Id) || g.Id.Any(char.IsControl) || !groupIds.Add(g.Id))
                        throw new InvalidDataException("方案分组标识异常。");
                    var trimmedName = g.Name?.Trim() ?? "";
                    if (trimmedName.Length is < 1 or > 30 || g.Name!.Any(char.IsControl))
                        throw new InvalidDataException("方案分组名称异常。");
                    var normBoard = Normalize(g.Board);
                    Check(normBoard);
                    if (!ReferenceEquals(normBoard, g.Board) || trimmedName != g.Name)
                    {
                        normalizedGroups[i] = g with { Name = trimmedName, Board = normBoard };
                        groupsChanged = true;
                    }
                    else
                    {
                        normalizedGroups[i] = g;
                    }
                }
            }

            if (ReferenceEquals(normA, design.A) && ReferenceEquals(normB, design.B) && !groupsChanged)
                return plan;

            return plan with
            {
                Design = design with
                {
                    A = normA,
                    B = normB,
                    Groups = groupsChanged ? normalizedGroups : design.Groups
                }
            };
        }
        var a = DesignBoard.Empty;
        foreach (var item in plan.Choices.OrderBy(p => p.Key))
        {
            Catalog.Get(item.Key, item.Value);
            a = Add(a, item.Value);
        }
        void Link(Layer from, Layer to)
        {
            if (plan.Choices.TryGetValue(from, out var x) && plan.Choices.TryGetValue(to, out var y))
                a = Connect(a, x, y);
        }
        Link(Layer.Client, Layer.Service);
        Link(Layer.Service, Layer.Data);
        Link(Layer.Host, Layer.Service);
        return plan with { Design = new(a, DesignBoard.Empty, false) };
    }

    private static DesignBoard Normalize(DesignBoard board)
    {
        if (board?.Edges is null || !board.Edges.Any(e => e is not null && e.Label is null))
            return board!;
        return board with
        {
            Edges = board.Edges.Select(e => e is not null && e.Label is null ? e with { Label = "" } : e!).ToArray()
        };
    }

    private static void Check(DesignBoard board)
    {
        if (board is null || board.Nodes is null || board.Edges is null)
            throw new InvalidDataException("项目缺少方案结构。");
        var ids = new HashSet<string>();
        foreach (var n in board.Nodes)
        {
            if (n is null || !ids.Add(n.Id) || !double.IsFinite(n.X) || !double.IsFinite(n.Y)
                || n.X < 0 || n.Y < 0 || n.X > 20000 || n.Y > 20000 || string.IsNullOrWhiteSpace(n.Location)
                || n.Location.Length > 60 || n.Location.Any(char.IsControl))
                throw new InvalidDataException("节点数据异常。");
            Info(n.Id);
        }
        if (board.Edges.Any(e => e is null || !ids.Contains(e.From) || !ids.Contains(e.To) || e.From == e.To
            || e.Label is null || e.Label.Length > 40 || e.Label.Any(char.IsControl))
            || board.Edges.DistinctBy(e => (e.From, e.To)).Count() != board.Edges.Length)
            throw new InvalidDataException("项目包含无效连线。");
    }

    private static DesignNode At(string id, int index, string location) =>
        new(id, 45 + index % 3 * 304, 45 + index / 3 * 158, location);

    public static DesignBoard Add(DesignBoard board, string id)
    {
        Info(id);
        if (board.Has(id)) return board;
        int i = 0;
        DesignNode n;
        do { n = At(id, i++, Unassigned); }
        while (board.Nodes.Any(p => Math.Abs(p.X - n.X) < 230 && Math.Abs(p.Y - n.Y) < 106));
        return board with { Nodes = [.. board.Nodes, n] };
    }

    public static DesignBoard Remove(DesignBoard board, string id) =>
        new(board.Nodes.Where(n => n.Id != id).ToArray(), board.Edges.Where(e => e.From != id && e.To != id).ToArray());

    public static DesignBoard Move(DesignBoard board, string id, double x, double y) =>
        !double.IsFinite(x) || !double.IsFinite(y) ? board : board with
        {
            Nodes = board.Nodes.Select(n => n.Id == id ? n with { X = Math.Clamp(x, 0, 20000), Y = Math.Clamp(y, 0, 20000) } : n).ToArray()
        };

    public static DesignBoard Assign(DesignBoard board, string id, string location)
    {
        var value = string.IsNullOrWhiteSpace(location) ? Unassigned : location.Trim();
        if (value.Length > 60 || value.Any(char.IsControl)) throw new ArgumentException("位置名称最多 60 个字符，不能含有控制字符。");
        return board with { Nodes = board.Nodes.Select(n => n.Id == id ? n with { Location = value } : n).ToArray() };
    }

    public static DesignBoard Arrange(DesignBoard board) => board with
    {
        Nodes = board.Nodes.Select((n, i) => At(n.Id, i, n.Location)).ToArray()
    };

    private static string NormalizeLabel(string? label)
    {
        var text = string.IsNullOrWhiteSpace(label) ? "" : label.Trim();
        if (text.Length > 40 || text.Any(char.IsControl))
            throw new ArgumentException("连线标注最多 40 个字符，不能含有控制字符。");
        return text;
    }

    public static DesignBoard Connect(DesignBoard board, string from, string to, string label = "")
    {
        var text = NormalizeLabel(label);
        if (from == to || !board.Has(from) || !board.Has(to) || board.Edges.Any(e => e.From == from && e.To == to))
            return board;
        return board with { Edges = [.. board.Edges, new DesignEdge(from, to, text)] };
    }

    public static DesignBoard LabelEdge(DesignBoard board, string from, string to, string label)
    {
        var text = NormalizeLabel(label);
        return board with { Edges = board.Edges.Select(e => e.From == from && e.To == to ? e with { Label = text } : e).ToArray() };
    }

    public static DesignBoard Disconnect(DesignBoard board, string from, string to) => board with
    {
        Edges = board.Edges.Where(e => !(e.From == from && e.To == to)).ToArray()
    };

    public static string EdgeText(DesignEdge e) =>
        string.IsNullOrWhiteSpace(e.Label) ? $"{Info(e.From).Name} → {Info(e.To).Name}" : $"{Info(e.From).Name} → {Info(e.To).Name}（{e.Label}）";

    // These are browsing shortcuts, not an assertion that every requirement is covered.
    public static IEnumerable<(ComponentInfo Info, string Reason)> Candidates(ProjectPlan plan)
    {
        if (plan.Offline && !plan.Mobile)
            yield return (Knowledge.Get("winui"), "若现场为 Windows 终端，可先核对桌面客户端。离线同步仍需单独设计。");
        else
            yield return (Knowledge.Get("react"), plan.Mobile ? "先了解浏览器端业务页面，另行验证手机适配。" : "从浏览器端管理页面与接口联调入手。");
        yield return (Knowledge.Get("aspnet"), "核对业务查询与更新接口。");
        if (plan.Realtime) yield return (Knowledge.Get("signalr"), "项目要求实时更新，先核对推送机制。");
        if (plan.Users > 1) yield return (Knowledge.Get("sqlserver"), "多人修改记录时，先核对事务和并发更新。");
        if (plan.Offline || plan.Users == 1)
            yield return (Knowledge.Get("sqlite"), "查阅本地文件示例。测试示例不能证明离线同步已实现。");
        yield return plan.WindowsServer
            ? (Knowledge.Get("iis"), "已有 Windows Server，可检查 IIS 站点部署步骤。")
            : (Knowledge.Get("docker"), "未指定 Windows 服务器，可评估镜像部署环境。");
    }

    public static IEnumerable<string> Review(DesignBoard board, ProjectPlan plan)
    {
        if (board.Nodes.Length == 0) { yield return "购物车为空"; yield break; }
        int unassigned = board.Nodes.Count(n => n.Location == Unassigned);
        if (unassigned > 0) yield return $"{unassigned} 项待分配部署位置";
        if (board.Nodes.Length > 1)
        {
            int isolated = board.Nodes.Count(n => !board.Edges.Any(e => e.From == n.Id || e.To == n.Id));
            if (isolated > 0) yield return $"{isolated} 项尚未连线";
        }
        if (plan.Mobile && board.Has("winui")) yield return "已要求手机访问，请核实是否另有手机入口。";
        if (!plan.WindowsServer && board.Has("iis")) yield return "已选择 IIS，请核实 Windows 宿主。";
        if (plan.Offline) yield return "已要求离线操作，请确认暂存、同步和冲突处理。";
        if (plan.Realtime) yield return "已要求实时更新，请确认断开和重连行为。";
        if (board.Nodes.Any(n => !Knowledge.TryGet(n.Id, out _))) yield return "有旧组件缺少对应笔记，请手动确认。";
    }
}

public sealed record DesignDiff(string[] Shared, string[] OnlyA, string[] OnlyB,
    DesignEdge[] SharedEdges, DesignEdge[] EdgesA, DesignEdge[] EdgesB, string[] Moved)
{
    public static DesignDiff Compare(DesignBoard a, DesignBoard b)
    {
        var left = a.Nodes.ToDictionary(n => n.Id);
        var right = b.Nodes.ToDictionary(n => n.Id);
        var common = left.Keys.Intersect(right.Keys).ToArray();
        return new(common, left.Keys.Except(right.Keys).ToArray(), right.Keys.Except(left.Keys).ToArray(),
            a.Edges.Intersect(b.Edges).ToArray(), a.Edges.Except(b.Edges).ToArray(), b.Edges.Except(a.Edges).ToArray(),
            common.Where(id => left[id].Location != right[id].Location).ToArray());
    }
}
