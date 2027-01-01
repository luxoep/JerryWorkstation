namespace JerryWorkstation.Core;

public enum DeliveryScope { Current, Comparison, Custom, All }

/// <summary>Builds a detached view for a report or presentation. Never save this projection over the source.</summary>
public static class Delivery
{
    public static string[] GroupIds(ProjectPlan plan, DeliveryScope scope, IEnumerable<string>? groupIds = null) =>
        SelectIds(Studio.Upgrade(plan).Design!, scope, groupIds);

    private static string[] SelectIds(WorkspaceDesign design, DeliveryScope scope, IEnumerable<string>? groupIds)
    {
        switch (scope)
        {
            case DeliveryScope.Current:
                return [design.ActiveGroup().Id];
            case DeliveryScope.Comparison:
                var (left, right) = design.Comparison();
                if (right is null) throw new InvalidOperationException(Loc.Pick("对比交付需要两个方案分组。", "Choose two groups to compare."));
                return [left.Id, right.Id];
            case DeliveryScope.Custom:
                var ids = groupIds?.ToArray() ?? [];
                if (ids.Length == 0) throw new ArgumentException(Loc.Pick("请至少选择一个方案分组。", "Choose at least one group."), nameof(groupIds));
                // FindGroup also accepts legacy aliases. Delivery must match only the explicit, visible IDs.
                var available = design.AllGroups().Select(g => g.Id).ToHashSet(StringComparer.Ordinal);
                if (ids.Any(id => !available.Remove(id)))
                    throw new ArgumentException(Loc.Pick("选中的方案分组重复或已不存在，请重新选择。", "Invalid or duplicate group. Choose again."), nameof(groupIds));
                return ids;
            case DeliveryScope.All:
                return design.AllGroups().Select(g => g.Id).ToArray();
            default:
                throw new ArgumentOutOfRangeException(nameof(scope));
        }
    }

    public static ProjectPlan Create(ProjectPlan plan, DeliveryScope scope, IEnumerable<string>? groupIds = null)
    {
        var source = Studio.Upgrade(plan);
        var design = source.Design!;
        var ids = SelectIds(design, scope, groupIds);
        var available = design.AllGroups().ToDictionary(g => g.Id);
        var groups = ids.Select(id => available[id].Snapshot()).ToArray();
        var (left, right) = design.Comparison();
        bool keepPair = right != null && ids.Contains(left.Id) && ids.Contains(right.Id);
        string? leftId = groups.Length == 1 ? null : keepPair ? left.Id : ids[0];
        string? rightId = groups.Length == 1 ? null : keepPair ? right!.Id : ids[1];
        string active = design.ActiveGroup().Id;
        if (!ids.Contains(active)) active = ids[0];

        // A, B and Choices can also hold project data outside the chosen groups.
        var projected = new WorkspaceDesign(groups[0].Board, groups.Length > 1 ? groups[1].Board : DesignBoard.Empty,
            groups.Length > 1 && active == ids[1], groups, active, leftId, rightId);
        return source with { Design = projected, Choices = new() };
    }
}
