using JerryWorkstation.Core;

internal static class DeliveryTests
{
    public static void Run()
    {
        var project = Studio.New("客户方案") with { WindowsServer = false, Intranet = false };
        var board = Studio.Add(Studio.Add(DesignBoard.Empty, "react"), "aspnet");
        board = Studio.Connect(board, "react", "aspnet", "**API** [doc](test) | <route>");
        var source = project.Design!.RenameGroup("g1", "正式版").WithActive(board).AddGroup("内部草稿");
        string draft = source.ActiveGroup().Id;
        source = source.WithActive(Studio.Add(DesignBoard.Empty, "nginx")).DuplicateGroup("g1", "候选版");
        string alternate = source.ActiveGroup().Id;
        source = source.SelectComparison(alternate, true).SelectComparison("g1", false).SelectGroup(draft);
        project = project with { Design = source, Choices = new() { [Layer.Host] = "nginx" } };

        var pair = Delivery.Create(project, DeliveryScope.Comparison);
        var selected = pair.Design!;
        Check(Delivery.GroupIds(project, DeliveryScope.Comparison).SequenceEqual([alternate, "g1"]) &&
            selected.AllGroups().Select(g => g.Id).SequenceEqual([alternate, "g1"]), "Comparison order changed.");
        Check(selected.ActiveGroup().Id == alternate && !selected.A.Has("nginx") && !selected.B.Has("nginx")
            && selected.FindGroup(draft) == null && pair.Choices.Count == 0, "Draft survived projection.");
        var report = MarkdownExporter.Render(pair);
        Check(report.Contains("## 方案对比（候选版 / 正式版）") && !report.Contains("内部草稿") && !report.Contains("Nginx")
            && report.IndexOf("## 候选版", StringComparison.Ordinal) < report.IndexOf("## 正式版", StringComparison.Ordinal),
            "Excluded group or wrong order in report.");
        Check(report.Contains(@"共用的连线　React → ASP.NET Core（\*\*API\*\* \[doc\](test) \| &lt;route&gt;）")
            && !report.Contains("**API**") && !report.Contains("[doc](test)"), "Shared label not literal.");
        Check(report.Contains("未限定内网") && report.Contains("未确认 Windows Server") && !report.Contains("允许外部访问"),
            "An unconfirmed requirement became an assertion.");
        var single = Delivery.Create(project, DeliveryScope.Current);
        Check(single.Design!.ActiveGroup().Id == draft && single.Design.B.Nodes.Length == 0
            && single.Design.Comparison().Right == null && !MarkdownExporter.Render(single).Contains("## 方案对比"),
            "Single-group delivery has another group.");
        var custom = Delivery.Create(project, DeliveryScope.Custom, [draft, alternate]);
        Check(custom.Design!.Comparison().Left.Id == draft && custom.Design.Comparison().Right!.Id == alternate
            && !MarkdownExporter.Render(custom).Contains("正式版") && MarkdownExporter.Render(custom).Contains(@"仅 候选版 的连线　React → ASP.NET Core（\*\*API\*\*"),
            "Custom delivery leaked an original comparison or unescaped label.");
        var all = Delivery.Create(project, DeliveryScope.All);
        Check(all.Design!.AllGroups().Length == 3 && all.Design.Comparison().Left.Id == alternate &&
            all.Design.Comparison().Right!.Id == "g1" && all.Design.ActiveGroup().Id == draft, "All groups changed.");
        foreach (string[] invalid in new string[][] { [], [draft, draft], ["A"], ["removed"] })
        {
            try { Delivery.Create(project, DeliveryScope.Custom, invalid); }
            catch (ArgumentException) { continue; }
            throw new InvalidOperationException("Invalid group selection was accepted.");
        }
        bool refused = false;
        try { Delivery.GroupIds(single, DeliveryScope.Comparison); }
        catch (InvalidOperationException) { refused = true; }
        Check(refused, "Single-group comparison was accepted.");
        var legacy = Delivery.Create(project with { Design = new(board, DesignBoard.Empty, true) }, DeliveryScope.Current);
        Check(legacy.Design!.TotalComponents() == 0 && legacy.Design.AllGroups().Length == 1 &&
            legacy.Design.ActiveGroup().Id == "b", "Empty legacy B leaked A.");
        var large = project.Design!;
        for (int i = 4; i <= 12; i++) large = large.AddGroup($"Group {i}");
        Check(Delivery.Create(project with { Design = large }, DeliveryScope.All).Design!.AllGroups().Length == 12,
            "Large delivery was truncated.");
        Check(project.Choices.Count == 1 && project.Design!.AllGroups().Length == 3, "Source changed during delivery.");
        source.FindGroup(alternate)!.Board.Edges[0] = new("aspnet", "react", "new label");
        source.FindGroup("g1")!.Board.Nodes[0] = new("vite", 0, 0, Studio.Unassigned);
        Check(MarkdownExporter.Render(pair) == report, "Snapshot changed after an edit.");
        Console.WriteLine("PASS  Delivery scopes, ordered groups, draft exclusion, frozen data, explicit requirements and literal Markdown");

        var locations = new Dictionary<string, string>
        {
            ["a"] = "server", ["b"] = "server", ["c"] = "client",
            ["x"] = Studio.Unassigned, ["y"] = Studio.Unassigned
        };
        DesignEdge[] links = [new("a", "b"), new("b", "c"), new("x", "a"), new("a", "y"), new("x", "y")];
        var counts = DeploymentRoutes.Count(links, locations);
        Check(counts == new RouteCounts(1, 1, 3) && counts.Total == links.Length &&
            DeploymentRoutes.Classify(Studio.Unassigned, Studio.Unassigned).Caption() == "待分配" &&
            report.Contains("同区 0 · 跨区 0 · 待分配 1"), "Inconsistent route status.");
        Console.WriteLine("PASS  Deployment route states and totals including one or both unassigned endpoints");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
