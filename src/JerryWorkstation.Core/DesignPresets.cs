namespace JerryWorkstation.Core;

/// <summary>Local examples and editable workstation suggestions. No inference is an article quotation.</summary>
public enum Starter { Web, Desktop, Python }

public sealed class DesignPreset
{
    private readonly WorkspaceDesign _source;
    private readonly DesignBoard _before;
    private readonly string _name;
    public DesignBoard Board { get; }
    public int NewLocations { get; }
    public int NewLinks => Board.Edges.Length - _before.Edges.Length;
    public bool IsExample => _source.Active().Nodes.Length == 0;
    public PlanGroup? Existing => _source.AllGroups().FirstOrDefault(g =>
        g.Board.Nodes.SequenceEqual(Board.Nodes) && g.Board.Edges.SequenceEqual(Board.Edges));
    public bool CanApply => _source.CanAddGroup() || Existing != null;

    public static string Title(Starter example) => example switch
    {
        Starter.Web => Loc.Pick("Web 业务系统", "Web application"),
        Starter.Desktop => Loc.Pick("本地桌面", "Local desktop"),
        Starter.Python => Loc.Pick("Python 接口", "Python API"),
        _ => throw new ArgumentOutOfRangeException(nameof(example))
    };

    public DesignPreset(WorkspaceDesign source, Starter example = Starter.Web)
    {
        _source = source;
        _before = source.Active().Snapshot();
        if (IsExample)
        {
            string[] ids = example switch
            {
                Starter.Web => ["react", "aspnet", "sqlserver"],
                Starter.Desktop => ["winui", "sqlite"],
                Starter.Python => ["fastapi", "sqlite"],
                _ => throw new ArgumentOutOfRangeException(nameof(example))
            };
            _before = ids.Aggregate(DesignBoard.Empty, Studio.Add);
        }

        var result = _before;
        foreach (var node in _before.Nodes)
        {
            if (node.Location != Studio.Unassigned || !Knowledge.TryGet(node.Id, out var tech)) continue;
            string zone = tech.Environment;
            if (node.Id == "sqlite" && !_before.Nodes.Any(n => n.Id is "aspnet" or "fastapi" or "express"))
            {
                var clients = _before.Nodes.Where(n => n.Id is "winui" or "winforms" or "tauri").ToArray();
                if (clients.Length == 1 && clients[0].Location == Studio.Unassigned)
                    zone = Knowledge.Get(clients[0].Id).Environment;
            }
            result = Studio.Assign(result, node.Id, zone);
            NewLocations++;
        }

        // Use a single unambiguous API and store. Do not add a conflicting reverse edge.
        string? Only(params string[] ids)
        {
            var matches = ids.Where(result.Has).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }
        void Link(string? from, string? to, string label)
        {
            if (from == null || to == null || result.Edges.Any(e => e.From == to && e.To == from)) return;
            result = Studio.Connect(result, from, to, label);
        }

        var api = Only("aspnet", "fastapi", "express");
        var db = Only("sqlserver", "sqlite", "mongodb");
        var desktop = Only("winui", "winforms", "tauri");
        if (api != null)
        {
            foreach (var client in new[] { "react", "winui", "tauri", "winforms" })
                Link(client, result.Has("nginx") ? "nginx" : api, "HTTPS / JSON");
            Link("nginx", api, "HTTP");
            if (api == "aspnet")
            {
                Link("swagger", api, "OpenAPI");
                Link("iis", api, "HTTP");
                Link("react", "signalr", "SignalR");
            }
            var library = api == "aspnet" ? Only("efcore", "adonet") : null;
            if (library != null) Link(api, library, ".NET");
            if (library == "efcore" && db is "sqlserver" or "sqlite") Link(library, db, "SQL");
            else if (library == "adonet" && db == "sqlserver") Link(library, db, "SQL");
            else if (library == null && !(api == "aspnet" && result.Has("efcore") && result.Has("adonet")))
                Link(api, db, db == "mongodb" ? "BSON" : "SQL");
        }
        else if (!result.Has("aspnet") && !result.Has("fastapi") && !result.Has("express"))
        {
            if (db == "sqlite") Link(desktop, db, "SQL");
            Link(desktop, "onnx", "Inference");
            Link(desktop, "lucene", "Search");
            Link(desktop, "closedxml", "XLSX");
        }

        _name = IsExample ? Title(example) : Loc.Pick("架构预案", "Architecture preview");
        // Compress unused columns. The original board, including hand-placed coordinates, stays intact.
        static int Column(DesignNode n) => n.Id switch
        {
            "nginx" or "iis" or "swagger" or "signalr" => 1,
            _ => Knowledge.Order(n.Id) switch
            {
                0 or 4 => 0, 1 => 2, 2 or 6 => 3, 3 => 4, _ => 5
            }
        };
        var columns = result.Nodes.GroupBy(Column).OrderBy(g => g.Key);
        Board = result with
        {
            Nodes = columns.SelectMany((group, x) => group.Select((node, y) =>
                node with { X = 45 + 304 * x, Y = 45 + 158 * y })).ToArray()
        };
    }

    public WorkspaceDesign Apply(WorkspaceDesign current)
    {
        if (!ReferenceEquals(current, _source))
            throw new InvalidOperationException(Loc.Pick("方案已更改，请重新预览。", "Design changed. Preview it again."));
        if (Existing is { } same) return current.SelectGroup(same.Id);
        string name = _name;
        for (int i = 2; current.AllGroups().Any(g => g.Name.Equals(name, StringComparison.OrdinalIgnoreCase)); i++)
            name = $"{_name} {i}";
        return current.AddGroup(name).WithActive(Board.Snapshot());
    }
}
