namespace JerryWorkstation.Core;

public enum RouteState { SameZone, CrossZone, Pending }

public readonly record struct RouteCounts(int SameZone, int CrossZone, int Pending)
{
    public int Total => SameZone + CrossZone + Pending;
    public string Summary => (Loc.English ? $"Local {SameZone} · Cross-zone {CrossZone} · Pending {Pending}" : $"同区 {SameZone} · 跨区 {CrossZone} · 待分配 {Pending}");
}

public static class DeploymentRoutes
{
    public static RouteState Classify(string from, string to) =>
        from == Studio.Unassigned || to == Studio.Unassigned ? RouteState.Pending :
        from == to ? RouteState.SameZone : RouteState.CrossZone;

    public static string Caption(this RouteState state) => state switch
    {
        RouteState.SameZone => Loc.Pick("同区", "Same zone"),
        RouteState.CrossZone => Loc.Pick("跨区", "Cross-zone"),
        RouteState.Pending => Loc.Pick("待分配", "Pending"),
        _ => throw new ArgumentOutOfRangeException(nameof(state))
    };

    public static RouteCounts Count(IEnumerable<DesignEdge> edges, IReadOnlyDictionary<string, string> locations)
    {
        int same = 0, cross = 0, pending = 0;
        foreach (var edge in edges)
        {
            switch (Classify(locations[edge.From], locations[edge.To]))
            {
                case RouteState.SameZone: same++; break;
                case RouteState.CrossZone: cross++; break;
                case RouteState.Pending: pending++; break;
            }
        }
        return new(same, cross, pending);
    }
}
