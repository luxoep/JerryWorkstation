namespace JerryWorkstation.Core;

public enum Layer { Client, Service, Data, Host }

public sealed record ProjectPlan
{
    public Guid Id { get; init; } = Guid.NewGuid();
    // Storage concurrency token. New projects and recovered copies start at zero.
    [System.Text.Json.Serialization.JsonIgnore]
    public long Revision { get; init; }
    public string Name { get; init; } = "仓库管理系统";
    public string Notes { get; init; } = "";
    public int Users { get; init; } = 50;
    public bool Intranet { get; init; } = true;
    public bool WindowsServer { get; init; } = true;
    public bool Offline { get; init; }
    public bool Mobile { get; init; }
    public bool Realtime { get; init; }
    public Dictionary<Layer, string> Choices { get; init; } = new();
    public WorkspaceDesign? Design { get; init; }
    public ProjectPlan Snapshot() => this with { Choices = new(Choices), Design = Design?.Snapshot() };
}

public sealed record Technology(string Id, string Name, string Summary, string Benefit, string Tradeoff, string? Url = null);

public enum Severity { Info, Warning, Conflict }
public sealed record Finding(Severity Severity, string Title, string Detail, Layer? Layer = null);
