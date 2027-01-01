using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using JerryWorkstation.Core;
using JerryWorkstation.Storage;

if (args is ["--read-back", var databasePath, var projectId])
{
    // Open the same SQLite file in a fresh process without reusing any in-memory state.
    var store = new ProjectStore(databasePath);
    await store.InitializeAsync();
    var loaded = Studio.Upgrade(await store.LoadAsync(Guid.Parse(projectId))
        ?? throw new InvalidDataException("Saved plan was missing."));
    var expected = Example.Build();
    var design = loaded.Design!;
    Check(design.EditingB && design.Active() == design.B, "Active board did not persist.");
    SameBoard(design.A, expected.Design!.A);
    SameBoard(design.B, expected.Design.B);
    Check(MarkdownExporter.Render(loaded) == MarkdownExporter.Render(expected), "Report changed after reload.");
    return;
}
if (args.Length > 0 && args is not ["--sample", _])
    throw new ArgumentException("Expected no arguments or --sample <output.md>.");

var plan = Example.Build();
PresetTests.Run();
var pair = plan.Design!;
var a = pair.A;
var b = pair.B;
var blank = Studio.New();
Check(!blank.Design!.EditingB && blank.Choices.Count == 0, "Unexpected initial plan.");
SameBoard(blank.Design.A, DesignBoard.Empty);
SameBoard(blank.Design.B, DesignBoard.Empty);
var emptyReport = MarkdownExporter.Render(blank);
Check(!emptyReport.Contains("mermaid") && !emptyReport.Contains("React"), "Empty board filled by recommendations.");
Check(Studio.Review(blank.Design.Active(), blank).Single().Contains("购物车为空"), "Empty state missing.");
Check(Studio.Upgrade(blank with { Choices = new() { [Layer.Client] = "react" } }).Design!.A.Nodes.Length == 0,
    "Old choices resurrected on an intentionally blank cart.");
var legacy = new ProjectPlan
{
    Choices = new()
    {
        [Layer.Client] = "vue", [Layer.Service] = "spring",
        [Layer.Data] = "postgres", [Layer.Host] = "iis"
    }
};
var upgraded = Studio.Upgrade(legacy);
var upgradedA = upgraded.Design!.A;
Check(upgradedA.Nodes.Select(n => n.Id).SequenceEqual(["vue", "spring", "postgres", "iis"])
    && upgradedA.Edges.SequenceEqual([new("vue", "spring"), new("spring", "postgres"), new("iis", "spring")]),
    "Legacy components or links lost during upgrade.");
SameBoard(upgraded.Design.B, DesignBoard.Empty);
SameBoard(Studio.Upgrade(upgraded).Design!.A, upgradedA);
Check(Studio.Info("vue").Url == "" && MarkdownExporter.Render(upgraded).Contains("未收录"),
    "Legacy component received an unsupported reference.");
Console.WriteLine("PASS  Empty A/B, explicit empty project, legacy choices and repeatable upgrade");

SameBoard(Studio.Add(a, "react"), a);
SameBoard(Studio.Connect(a, "react", "iis"), a);
SameBoard(Studio.Connect(a, "react", "react"), a);
SameBoard(Studio.Connect(a, "react", "missing"), a);
var reverse = Studio.Connect(a, "iis", "react");
Check(reverse.Edges.Length == a.Edges.Length + 1, "Lost a directed reverse edge.");
SameBoard(Studio.Disconnect(reverse, "iis", "react"), a);
var removed = Studio.Remove(reverse, "iis");
Check(!removed.Has("iis") && removed.Edges.SequenceEqual([new("aspnet", "sqlserver")]),
    "Removal lost an unrelated edge or left dangling edges.");
Check(Studio.Review(removed, plan).Any(x => x.Contains("尚未连线")), "Unconnected node not reported.");
var moved = Studio.Move(a, "react", 944.25, 611.75);
Check(moved.Nodes[0] == a.Nodes[0] with { X = 944.25, Y = 611.75 }, "Node movement lost precision.");
SameBoard(Studio.Move(a, "react", double.NaN, 433), a);
Check(Studio.Move(a, "react", -12, 20300).Nodes[0] is { X: 0, Y: 20000 }, "Coordinate bounds.");
var arranged = Studio.Arrange(moved);
Check(arranged.Edges.SequenceEqual(a.Edges) && arranged.Nodes.Select(n => n.Location).SequenceEqual(a.Nodes.Select(n => n.Location)),
    "Auto layout lost a deployment assignment or connection.");
var waiting = Studio.Assign(a, "react", "  ");
Check(waiting.Nodes[0].Location == Studio.Unassigned && Studio.Review(waiting, plan).Any(x => x.Contains("待分配")),
    "Unassigned deployment was not reported.");
Check(Studio.Assign(a, "react", "  测试站  ").Nodes[0].Location == "测试站", "Location not trimmed.");
foreach (var invalid in new[] { "站点\n测试", new string('长', 61) })
{
    Throws<ArgumentException>(() => Studio.Assign(a, "react", invalid));
    Reject(a with { Nodes = [a.Nodes[0] with { Location = invalid }], Edges = [] });
}
Reject(a with { Nodes = [.. a.Nodes, a.Nodes[0]] });
Reject(a with { Nodes = [new("react", double.PositiveInfinity, 0, "测试站")], Edges = [] });
Reject(a with { Edges = [new("react", "react")] });
Reject(a with { Edges = [new("react", "missing")] });
Reject(a with { Edges = [.. a.Edges, a.Edges[0]] });
Reject(a with { Edges = [.. a.Edges, a.Edges[0] with { Label = "重复" }] });

var labeled = Studio.LabelEdge(a, "react", "iis", "  HTTPS  ");
Check(labeled.Edges.Single(e => e is { From: "react", To: "iis" }).Label == "HTTPS", "Edge label not trimmed.");
SameBoard(Studio.Connect(labeled, "react", "iis", "ignored"), labeled);
Check(Studio.EdgeText(labeled.Edges.Single(e => e is { From: "react", To: "iis" })) == "React → IIS（HTTPS）",
    "Labeled edge text mismatch.");
Check(Studio.EdgeText(new("react", "iis")) == "React → IIS", "Blank edge text mismatch.");
var cleared = Studio.LabelEdge(labeled, "react", "iis", "   ");
SameBoard(cleared, a);
Check(Studio.Disconnect(labeled, "react", "iis").Edges.Length == a.Edges.Length - 1,
    "Labeled edge failed to disconnect.");
var connectedWithLabel = Studio.Connect(a, "iis", "react", "  反向回调  ");
Check(connectedWithLabel.Edges.Last() == new DesignEdge("iis", "react", "反向回调"),
    "Connect with label failed.");
foreach (var badLabel in new[] { "标注\n换行", new string('线', 41) })
{
    Throws<ArgumentException>(() => Studio.LabelEdge(a, "react", "iis", badLabel));
    Throws<ArgumentException>(() => Studio.Connect(a, "iis", "react", badLabel));
    Reject(a with { Edges = [new("react", "iis", badLabel)] });
}
const string legacyJson = """
{
  "Id": "11111111-1111-1111-1111-111111111111",
  "Name": "旧格式标注",
  "Notes": "",
  "Users": 50,
  "Intranet": true,
  "WindowsServer": true,
  "Offline": false,
  "Mobile": false,
  "Realtime": false,
  "Choices": {},
  "Design": {
    "A": {
      "Nodes": [
        { "Id": "react", "X": 45, "Y": 45, "Location": "浏览器" },
        { "Id": "aspnet", "X": 313, "Y": 45, "Location": "应用服务器" }
      ],
      "Edges": [
        { "From": "react", "To": "aspnet" }
      ]
    },
    "B": {
      "Nodes": [
        { "Id": "react", "X": 45, "Y": 45, "Location": "浏览器" },
        { "Id": "aspnet", "X": 313, "Y": 45, "Location": "应用服务器" }
      ],
      "Edges": [
        { "From": "react", "To": "aspnet", "Label": null }
      ]
    },
    "EditingB": false
  }
}
""";
var deserializedLegacy = JsonSerializer.Deserialize<ProjectPlan>(legacyJson)
    ?? throw new InvalidDataException("Legacy JSON deserialization failed.");
var upgradedLegacy = Studio.Upgrade(deserializedLegacy);
Check(upgradedLegacy.Design!.A.Edges[0] == new DesignEdge("react", "aspnet", "")
    && upgradedLegacy.Design.B.Edges[0] == new DesignEdge("react", "aspnet", ""),
    "Legacy JSON edge label upgrade mismatch.");
Console.WriteLine("PASS  Directed edges, labels, detach, move, auto layout, deployment, invalid data rejection");

var editB = pair.WithActive(Studio.Remove(pair.Active(), "winui"));
SameBoard(editB.A, a);
Check(!editB.B.Has("winui") && pair.B.Has("winui"), "B mutation leaked.");
foreach (var sourceIsB in new[] { true, false })
{
    var source = pair with { EditingB = sourceIsB };
    var copied = source.CopyAcross();
    SameBoard(copied.A, source.Active());
    SameBoard(copied.B, source.Active());
    var destination = sourceIsB ? copied.A : copied.B;
    destination.Nodes[0] = destination.Nodes[0] with { Location = "新位置" };
    destination.Edges[0] = new("custom", "arrow");
    Check(copied.Active().Nodes[0].Location != "新位置" && copied.Active().Edges[0].From != "custom",
        "Copied boards shared their arrays.");
}
var diff = DesignDiff.Compare(a, b);
Check(diff.OnlyA.SequenceEqual(["react", "iis"]) && diff.OnlyB.SequenceEqual(["winui", "nginx"])
    && diff.Shared.SequenceEqual(["aspnet", "sqlserver"]) && diff.Moved.SequenceEqual(["aspnet"]),
    "Incorrect component or location difference.");
Check(diff.SharedEdges.SequenceEqual([new("aspnet", "sqlserver")])
    && diff.EdgesA.SequenceEqual(a.Edges[..2]) && diff.EdgesB.SequenceEqual(b.Edges[..2]),
    "Incorrect directed edge difference.");
Check(DesignDiff.Compare(a, moved).Moved.Length == 0, "Canvas position mistaken for a deployment change.");
Console.WriteLine("PASS  Independent A/B edits, copies in both directions, components, edges and deployment diff");

const string contact = "author@example.com";
var report = MarkdownExporter.Render(plan);
Check(report.Contains("共用的连线　ASP.NET Core → SQL Server") && report.Contains("仅方案 A 的连线　React → IIS")
    && report.Contains("仅方案 B 的连线　WinUI 3 → Nginx"), "Connection summary mismatch.");
foreach (var input in new[] { plan, upgraded, legacy, blank })
{
    var signed = MarkdownExporter.Render(input, contact).ReplaceLineEndings("\n").TrimEnd();
    Check(signed.EndsWith("## 联系作者\n\n" + contact, StringComparison.Ordinal)
          && signed.Split(contact).Length == 2 && signed.Split("联系作者").Length == 2, "Signature duplicated or misplaced.");
    Check(!MarkdownExporter.Render(input, "  ").Contains("联系作者"), "Unexpected signature.");
}
Check(!report.Contains('@') && !report.Contains("联系作者"), "Unexpected contact in the public sample.");
var graphs = Regex.Matches(report, @"(?s)```mermaid\s*(.*?)```").Select(m => m.Groups[1].Value).ToArray();
Check(graphs.Length == 4 && graphs.All(g => g.Contains("flowchart LR") && g.Split(" --> ").Length == 4),
    "Expected separate architecture and deployment graphs for both boards.");
Check(!graphs[0].Contains("subgraph") && !graphs[2].Contains("subgraph")
    && graphs[1].Split("subgraph").Length == 4 && graphs[3].Split("subgraph").Length == 5,
    "Deployment grouping mismatch.");
var visible = report.Replace(@"\#", "#", StringComparison.Ordinal);
foreach (var node in a.Nodes.Concat(b.Nodes))
{
    var component = Knowledge.Get(node.Id);
    Check(report.Contains($"]({component.Url})") && report.Contains(node.Location)
        && visible.Contains(component.Direction) && visible.Contains(component.Guidance), $"Missing source or placement for {node.Id}.");
}
var unusual = plan with
{
    Name = "库存 | <A>\n# 标题",
    Notes = "<script>oops</script>\n```\n[打开](file:///x)",
    Design = pair.WithActive(Studio.Assign(Studio.Add(b, "sqlite"), "sqlite", "采集站 | \"A\"] --> D"))
};
var escaped = MarkdownExporter.Render(unusual);
Check(escaped.Contains("&lt;script&gt;") && escaped.Contains(@"采集站 \|") && !escaped.Contains("\n# 标题")
    && !escaped.Contains("[打开](file:") && escaped.Split("```").Length == 9, "Malformed Markdown.");
Check(escaped.Contains("#34;A#34;#93;") && escaped.Contains($"]({Knowledge.Get("sqlite").Url})"),
    "Mermaid label or URL fragment was not preserved safely.");
var labeledEdgePlan = plan with
{
    Design = pair with { A = Studio.LabelEdge(a, "react", "iis", "调用 \"A\" | ]") }
};
var labeledReport = MarkdownExporter.Render(labeledEdgePlan);
Check(labeledReport.Contains("仅方案 A 的连线　React → IIS（调用 \"A\" \\| \\]）"),
    "Summary did not escape the connection label.");
Check(labeledReport.Contains("n0 -->|\"调用 #34;A#34; #124; #93;\"| n1"),
    "Mermaid edge label was not rendered or escaped safely.");
Console.WriteLine("PASS  Markdown, four diagrams, original links, escaping, contact only once at end");

// Custom PlanGroup CRUD, validation, and report rendering
var customPlan = Studio.New("自定义分组项目");
var d0 = customPlan.Design!;
Check(d0.AllGroups().Length == 1 && d0.ActiveGroup().Name == "默认方案" && d0.TotalComponents() == 0,
    "Initial PlanGroup state mismatch.");
Throws<InvalidOperationException>(() => d0.RemoveGroup("g1"));
foreach (var badName in new[] { "", "   ", "分组\n换行", new string('名', 31) })
{
    Throws<ArgumentException>(() => d0.AddGroup(badName));
    Throws<ArgumentException>(() => d0.RenameGroup("g1", badName));
    Throws<ArgumentException>(() => d0.DuplicateGroup("g1", badName));
}
var d1 = d0.WithActive(Studio.Connect(Studio.Assign(Studio.Add(Studio.Add(DesignBoard.Empty, "react"), "aspnet"), "aspnet", "应用服务器"), "react", "aspnet"))
    .RenameGroup("g1", "  Web 桌面方案  ")
    .AddGroup("  移动端备用  ");
Check(d1.AllGroups().Length == 2 && d1.AllGroups()[0].Name == "Web 桌面方案" && d1.ActiveGroup().Name == "移动端备用"
    && d1.EditingB && d1.TotalComponents() == 2,
    "RenameGroup or AddGroup state mismatch.");
var g1Id = d1.AllGroups()[0].Id;
var g2Id = d1.AllGroups()[1].Id;
var d2 = d1.SelectGroup(g1Id);
Check(d2.ActiveGroup().Id == g1Id && !d2.EditingB && d2.Active().Nodes.Length == 2, "SelectGroup failed.");
var dDup = d2.DuplicateGroup(g1Id, "混合部署 | <C>");
Check(dDup.AllGroups().Length == 3 && dDup.ActiveGroup().Name == "混合部署 | <C>" && dDup.TotalComponents() == 4,
    "DuplicateGroup failed.");
var g3Id = dDup.AllGroups()[2].Id;
// Mutating duplicated board array must not affect source
dDup.Active().Nodes[0] = dDup.Active().Nodes[0] with { Location = "临时改动" };
Check(dDup.FindGroup(g1Id)!.Board.Nodes[0].Location == Studio.Unassigned, "DuplicateGroup shared board array.");
// Re-sync clean dDup without mutation, test CopyItemToGroup & MoveItemToGroup preserving Location
dDup = d2.DuplicateGroup(g1Id, "混合部署 | <C>");
g3Id = dDup.AllGroups()[2].Id;
var dCopiedItem = dDup.CopyItemToGroup("sqlserver", g2Id);
Check(dCopiedItem.FindGroup(g2Id)!.Board.Has("sqlserver") && dCopiedItem.TotalComponents() == 5,
    "CopyItemToGroup failed.");
// No transfer when the user declines disconnection. Count incoming and outgoing links.
var incident = Studio.Connect(dCopiedItem.FindGroup(g1Id)!.Board, "aspnet", "react", "响应");
var connected = dCopiedItem.SelectGroup(g1Id).WithActive(incident);
Check(incident.IncidentEdgeCount("aspnet") == 2
    && ReferenceEquals(connected, connected.MoveItemToGroup("aspnet", g1Id, g2Id)),
    "Connected transfers must require confirmation.");
var dMoved = connected.MoveItemToGroup("aspnet", g1Id, g2Id, allowDisconnect: true);
Check(!dMoved.FindGroup(g1Id)!.Board.Has("aspnet")
    && dMoved.FindGroup(g1Id)!.Board.Edges.Length == 0
    && dMoved.FindGroup(g2Id)!.Board.Nodes.Single(n => n.Id == "aspnet").Location == "应用服务器",
    "MoveItemToGroup did not remove source edge or preserve Location.");
SameBoard(connected.FindGroup(g1Id)!.Board, incident);
Check(connected.FindGroup(g2Id)!.Board.Nodes.Length == 1, "Move mutated its undo snapshot.");
var withDuplicate = connected.CopyItemToGroup("aspnet", g2Id).SelectGroup(g2Id);
var existing = withDuplicate.WithActive(Studio.Assign(withDuplicate.Active(), "aspnet", "备机"));
var dMovedExisting = existing.MoveItemToGroup("aspnet", g1Id, g2Id, allowDisconnect: true);
Check(ReferenceEquals(dMovedExisting, existing)
    && ReferenceEquals(existing, existing.CopyItemToGroup("aspnet", g2Id))
    && dMovedExisting.Active().Nodes.Single(n => n.Id == "aspnet").Location == "备机",
    "Duplicate transfer changed the target or lost the source.");
SameBoard(dMovedExisting.FindGroup(g1Id)!.Board, incident);
var loose = dMoved.MoveItemToGroup("react", g1Id, g2Id);
Check(!loose.FindGroup(g1Id)!.Board.Has("react") && loose.FindGroup(g2Id)!.Board.Has("react"),
    "A disconnected component could not be moved.");
Console.WriteLine("PASS  Protected cross-group transfer, incident links, duplicate, cancellation, deployment and undo snapshot");
// CopyGroupAcross
var dCopiedAcross = dMovedExisting.CopyGroupAcross(g3Id, g1Id);
SameBoard(dCopiedAcross.FindGroup(g1Id)!.Board, dCopiedAcross.FindGroup(g3Id)!.Board);
SameBoard(dCopiedAcross.CopyGroupAcross(g1Id, g1Id).FindGroup(g1Id)!.Board, dCopiedAcross.FindGroup(g1Id)!.Board);
// CopyAcross on custom groups (1 group -> duplicates, 2+ groups -> copies to first other group)
var singleCopy = d0.WithActive(Studio.Add(DesignBoard.Empty, "react")).CopyAcross();
Check(singleCopy.AllGroups().Length == 2 && singleCopy.AllGroups()[1].Name == "默认方案 副本"
    && singleCopy.Active().Has("react"),
    "CopyAcross on single custom group failed.");
var multiCopy = dCopiedItem.SelectGroup(g1Id).CopyAcross();
SameBoard(multiCopy.FindGroup(g2Id)!.Board, multiCopy.FindGroup(g1Id)!.Board);
// RemoveGroup (non-active keeps active; active switches to first remaining)
var dRemovedNonActive = dCopiedAcross.SelectGroup(g3Id).RemoveGroup(g2Id);
Check(dRemovedNonActive.AllGroups().Length == 2 && dRemovedNonActive.ActiveGroup().Id == g3Id,
    "RemoveGroup non-active changed active group.");
var dRemovedActive = dRemovedNonActive.RemoveGroup(g3Id);
Check(dRemovedActive.AllGroups().Length == 1 && dRemovedActive.ActiveGroup().Id == g1Id,
    "RemoveGroup active did not fall back to first remaining.");
// Max 12 groups
var maxed = d0;
for (int i = 2; i <= 12; i++) maxed = maxed.AddGroup($"分组 {i}");
Check(maxed.AllGroups().Length == 12 && !maxed.CanAddGroup(), "Group limit was not reached.");
var beforeLimitAttempts = maxed.Snapshot();
Throws<InvalidOperationException>(() => maxed.AddGroup("第 13 个分组"));
Throws<InvalidOperationException>(() => maxed.DuplicateGroup("g1", "第 13 个副本"));
Check(maxed.AllGroups().Select(g => g.Id).SequenceEqual(beforeLimitAttempts.AllGroups().Select(g => g.Id))
    && maxed.ActiveGroup().Id == beforeLimitAttempts.ActiveGroup().Id, "Limit failure changed the groups.");
var available = maxed.RemoveGroup(maxed.ActiveGroup().Id);
Check(available.CanAddGroup() && !available.DuplicateGroup("g1", "最后一个副本").CanAddGroup()
    && !available.AddGroup("最后一个名额").CanAddGroup(), "Released slot not available for both paths.");
Console.WriteLine("PASS  Group limit for add and duplicate, invalid names, re-enable after removal");
// Invalid Groups rejected by Studio.Upgrade
Throws<InvalidDataException>(() => Studio.Upgrade(Studio.New() with
{
    Design = new(DesignBoard.Empty, DesignBoard.Empty, false, [], null)
}));
Throws<InvalidDataException>(() => Studio.Upgrade(Studio.New() with
{
    Design = new(DesignBoard.Empty, DesignBoard.Empty, false,
        [new PlanGroup("dup", "A", DesignBoard.Empty), new PlanGroup("dup", "B", DesignBoard.Empty)], "dup")
}));
Throws<InvalidDataException>(() => Studio.Upgrade(Studio.New() with
{
    Design = new(DesignBoard.Empty, DesignBoard.Empty, false,
        [new PlanGroup("g1", "坏\n名", DesignBoard.Empty)], "g1")
}));
// Custom group DesignReport rendering
var customReportPlan = customPlan with { Design = dCopiedItem };
var customReport = MarkdownExporter.Render(customReportPlan);
Check(customReport.Contains("## 方案对比（Web 桌面方案 / 移动端备用）")
    && customReport.Contains("- 仅 Web 桌面方案　")
    && customReport.Contains("- 仅 移动端备用　")
    && customReport.Contains("- 仅 Web 桌面方案 的连线　React → ASP.NET Core")
    && customReport.Contains("## Web 桌面方案")
    && customReport.Contains("## 移动端备用")
    && customReport.Contains(@"## 混合部署 \| &lt;C&gt;")
    && Regex.Matches(customReport, @"```mermaid").Count == 6,
    "Custom PlanGroup Markdown report mismatch.");
Console.WriteLine("PASS  Custom PlanGroup CRUD, MoveItemToGroup location preservation, validation and report");

// The selectors, presentation and Markdown use this same ordered pair.
static void CheckPair(WorkspaceDesign design, string leftId, string? rightId)
{
    var (left, right) = design.Comparison();
    Check(left.Id == leftId && right?.Id == rightId, $"Unexpected comparison: {left.Id} / {right?.Id}.");
}
CheckPair(d0, g1Id, null);
Throws<InvalidOperationException>(() => d0.SelectComparison(g1Id, true));
Throws<ArgumentException>(() => dCopiedItem.SelectComparison("missing", false));
CheckPair(dDup, g1Id, g3Id); // default skips an empty middle group
var explicitEmpty = dDup.SelectComparison(g2Id, false);
CheckPair(explicitEmpty, g1Id, g2Id);
Check(MarkdownExporter.Render(customPlan with { Design = explicitEmpty }).Contains("## 方案对比（Web 桌面方案 / 移动端备用）"),
    "An explicit empty comparison group was replaced.");
var selected = dCopiedItem.SelectComparison(g3Id, true).RenameGroup(g3Id, "混合部署");
CheckPair(selected, g3Id, g2Id);
CheckPair(selected.Snapshot(), g3Id, g2Id);
CheckPair(selected.SelectGroup(g1Id).WithActive(b).DuplicateGroup(g2Id, "备用组"), g3Id, g2Id);
CheckPair(selected.SelectComparison(g2Id, true), g2Id, g3Id);
CheckPair(selected.SelectComparison(g3Id, false), g2Id, g3Id);
CheckPair(selected.RemoveGroup(g3Id), g1Id, g2Id);
CheckPair(selected.RemoveGroup(g2Id), g3Id, g1Id);
CheckPair(selected.RemoveGroup(g1Id).RemoveGroup(g2Id), g3Id, null);
CheckPair(selected with { ComparisonLeftId = "orphan" }, g1Id, g2Id);
CheckPair(selected with { ComparisonRightId = g3Id }, g3Id, g1Id);
CheckPair(upgradedLegacy.Design!, "a", "b");
var reverseLegacy = pair.SelectComparison("b", true);
CheckPair(reverseLegacy, "b", "a");
var reverseReport = MarkdownExporter.Render(plan with { Design = reverseLegacy });
Check(reverseReport.Contains("## B / A 对比") && reverseReport.Contains("仅 B　WinUI 3、Nginx")
    && reverseReport.IndexOf("仅 B　", StringComparison.Ordinal) < reverseReport.IndexOf("仅 A　", StringComparison.Ordinal),
    "Legacy comparison order not reflected in Markdown.");
var selectedPlan = customPlan with { Design = selected.SelectGroup(g1Id) };
var selectedReport = MarkdownExporter.Render(selectedPlan);
Check(selectedReport.Contains("## 方案对比（混合部署 / 移动端备用）")
    && selectedReport.Contains("- 仅 混合部署　React、ASP.NET Core")
    && selectedReport.Contains("- 仅 移动端备用　SQL Server")
    && selectedReport.Contains("## Web 桌面方案") && Regex.Matches(selectedReport, @"```mermaid").Count == 6,
    "Selected comparison did not preserve the ordered pair and all three detailed boards.");
Console.WriteLine("PASS  Ordered comparison, swap, explicit empty groups, rename, deletion, stale IDs and legacy A/B");

DeliveryTests.Run();

var folder = Path.Combine(Path.GetTempPath(), "JerryStudio-" + Guid.NewGuid().ToString("N"));
try
{
    var db = Path.Combine(folder, "projects.sqlite");
    var store = new ProjectStore(db);
    await store.InitializeAsync();
    await store.SaveAsync(legacy);
    await store.SaveAsync(blank);
    var draft = plan.Snapshot();
    var save = store.SaveAsync(draft);
    var export = MarkdownExporter.ExportAsync(draft, folder);
    draft.Design!.A.Nodes[0] = draft.Design.A.Nodes[0] with { Location = "未保存修改" };
    draft.Design.B.Edges[0] = new("nginx", "winui");
    await save;
    var file = await export;
    Check(Path.GetExtension(file) == ".md" && await File.ReadAllTextAsync(file, new UTF8Encoding(false, true)) == report,
        "File export did not preserve the snapshot.");
    var next = new ProjectStore(db);
    await next.InitializeAsync();
    Check((await next.ListAsync()).Count == 3, "Missing project.");
    SameBoard(Studio.Upgrade((await next.LoadAsync(legacy.Id))!).Design!.A, upgradedA);
    SameBoard(Studio.Upgrade((await next.LoadAsync(blank.Id))!).Design!.B, DesignBoard.Empty);
    var runner = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
    if (Path.GetFileNameWithoutExtension(runner.FileName).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
        runner.ArgumentList.Add(typeof(Example).Assembly.Location);
    foreach (var arg in new[] { "--read-back", db, plan.Id.ToString() })
        runner.ArgumentList.Add(arg);
    using var process = Process.Start(runner) ?? throw new InvalidOperationException("Could not launch reload test.");
    await process.WaitForExitAsync();
    Check(process.ExitCode == 0, "Cross-process verification failed.");
    var persistedLabeled = Studio.New("已标注连线") with
    {
        Design = new(Studio.LabelEdge(a, "react", "iis", "HTTP / JSON"), b, false)
    };
    await store.SaveAsync(persistedLabeled);
    var reloadedLabeled = Studio.Upgrade((await store.LoadAsync(persistedLabeled.Id))!);
    Check(reloadedLabeled.Design!.A.Edges.Any(e => e is { From: "react", To: "iis", Label: "HTTP / JSON" }),
        "Edge label did not persist across SQLite reload.");
    await store.SaveAsync(customReportPlan);
    var reloadStore = new ProjectStore(db);
    await reloadStore.InitializeAsync();
    var reloadedCustom = Studio.Upgrade((await reloadStore.LoadAsync(customReportPlan.Id))!);
    var rcDesign = reloadedCustom.Design!;
    Check(rcDesign.AllGroups().Length == 3
        && rcDesign.ActiveGroup().Id == customReportPlan.Design!.ActiveGroup().Id
        && rcDesign.AllGroups().Select(g => g.Name).SequenceEqual(["Web 桌面方案", "移动端备用", "混合部署 | <C>"])
        && MarkdownExporter.Render(reloadedCustom) == customReport,
        "Custom PlanGroup array did not persist identically across SQLite reload.");
    await store.SaveAsync(selectedPlan with { Revision = reloadedCustom.Revision });
    var restoredSelection = Studio.Upgrade((await reloadStore.LoadAsync(selectedPlan.Id))!);
    CheckPair(restoredSelection.Design!, g3Id, g2Id);
    Check(restoredSelection.Design!.ActiveGroup().Id == g1Id && MarkdownExporter.Render(restoredSelection) == selectedReport,
        "SQLite failed to preserve the ordered comparison independently of the active editing group.");
    Console.WriteLine("PASS  SQLite empty/legacy/new plans, custom PlanGroups and comparison, immutable save and export snapshots, second-process reload");
    var trial = Studio.New("预制案例 · Test");
    trial = trial with { Design = new DesignPreset(trial.Design!).Apply(trial.Design!) };
    await store.SaveAsync(trial);
    var reopened = Studio.Upgrade((await reloadStore.LoadAsync(trial.Id))!);
    SameBoard(reopened.Design!.Active(), trial.Design!.Active());
    Check(reopened.Design!.AllGroups().Length == 2 && reopened.Design.A.Nodes.Length == 0, "Lost preset source");
    Console.WriteLine("PASS  Preset copy persists with original and active group intact");
    if (args is ["--sample", var output])
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
        File.Copy(file, output, overwrite: false);
        Console.WriteLine($"Wrote {output}");
    }
}
finally
{
    if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
}

static void Check(bool valid, string message)
{
    if (!valid) throw new InvalidDataException(message);
}

static void SameBoard(DesignBoard actual, DesignBoard expected) =>
    Check(actual.Nodes.SequenceEqual(expected.Nodes) && actual.Edges.SequenceEqual(expected.Edges), "Board mismatch.");

static void Throws<T>(Action operation) where T : Exception
{
    try { operation(); }
    catch (T) { return; }
    throw new InvalidDataException($"Expected {typeof(T).Name}.");
}

static void Reject(DesignBoard malformed) =>
    Throws<InvalidDataException>(() => Studio.Upgrade(Studio.New() with { Design = new(malformed, DesignBoard.Empty, false) }));
