using System.Text;
using static JerryWorkstation.Core.MarkdownExporter;

namespace JerryWorkstation.Core;

internal static class DesignReport
{
    // Labels come from user input. Encode Mermaid markup as numeric entities.
    private static string MermaidText(string value) =>
        string.Concat(value.EnumerateRunes().Select(c =>
            Rune.IsLetterOrDigit(c) || c.Value == 32 ? c.ToString() : $"#{c.Value};"));

    private static string Join(IEnumerable<string> ids)
    {
        var names = ids.Select(id => Studio.Info(id).Name).ToArray();
        return names.Length > 0 ? string.Join(Loc.Pick("、", ", "), names) : Loc.Pick("无", "None");
    }

    public static string Render(ProjectPlan plan, string? email)
    {
        var design = Studio.Upgrade(plan).Design!;
        var doc = new StringBuilder();
        void Line(string text = "") => doc.AppendLine(text);
        Line((Loc.English ? $"# {Escape(plan.Name)} · Technology selection" : $"# {Escape(plan.Name)} · 技术选型方案"));
        Line();
        Line($"Jerry Workstation · Professional · {DateTime.Today:yyyy-MM-dd}");
        Line();
        Line(Loc.Pick("## 项目需求", "## Requirements"));
        Line();
        Line(Loc.English
            ? $"{plan.Users} expected users · {(plan.Intranet ? "Intranet only" : "No intranet restriction")} · {(plan.WindowsServer ? "Windows Server available" : "Windows Server unconfirmed")}"
            : $"预计 {plan.Users} 人使用，{(plan.Intranet ? "仅限内网访问" : "未限定内网")}，{(plan.WindowsServer ? "已有 Windows Server" : "未确认 Windows Server")}。");
        Line();
        foreach (var (label, on) in new[] { (Loc.Pick("手机访问", "Mobile access"),plan.Mobile),(Loc.Pick("离线操作", "Offline access"),plan.Offline),(Loc.Pick("实时更新", "Live updates"),plan.Realtime) })
            Line($"- [{(on ? "x" : " ")}] {label}");
        if (!string.IsNullOrWhiteSpace(plan.Notes))
        {
            Line();
            foreach (var row in plan.Notes.ReplaceLineEndings("\n").Split('\n')) Line("> " + Escape(row));
        }
        void Board(string heading, DesignBoard board)
        {
            Line();
            Line(heading);
            Line();
            if (board.Nodes.Length == 0) { Line(Loc.Pick("此方案尚未添加组件。", "No components yet.")); return; }
            Line(Loc.Pick("| 组件 | 适用方向 | 知识指引 | 原文出处 | 部署位置 |", "| Component | Use case | Guidance | Source (Chinese) | Location |"));
            Line("| --- | --- | --- | --- | --- |");
            foreach (var node in board.Nodes)
            {
                var info = Studio.Info(node.Id);
                var link = info.Url.Length == 0 ? Loc.Pick("未收录", "No source") : $"[{Escape(info.ArticleTitle)}]({info.Url})";
                Line($"| {Escape(info.Name)} | {Escape(info.Direction)} | {Escape(info.Guidance)} | {link} | {Escape(Loc.Place(node.Location))} |");
            }

            void Graph(bool topology)
            {
                Line();
                Line(topology ? Loc.Pick("### 部署拓扑", "### Deployment topology") : Loc.Pick("### 架构连线", "### Architecture"));
                Line();
                Line("```mermaid");
                Line("flowchart LR");
                var indexes = board.Nodes.Select((n, i) => (n.Id, i)).ToDictionary(p => p.Id, p => p.i);
                string Define(DesignNode n) => $"n{indexes[n.Id]}[\"{Studio.Info(n.Id).Name}\"]";
                if (topology)
                {
                    int group = 0;
                    foreach (var zone in board.Nodes.GroupBy(n => n.Location))
                    {
                        Line($"    subgraph g{group++}[\"{MermaidText(Loc.Place(zone.Key))}\"]");
                        foreach (var n in zone) Line("        " + Define(n));
                        Line("    end");
                    }
                }
                else foreach (var n in board.Nodes) Line("    " + Define(n));
                foreach (var edge in board.Edges)
                    Line(string.IsNullOrWhiteSpace(edge.Label)
                        ? $"    n{indexes[edge.From]} --> n{indexes[edge.To]}"
                        : $"    n{indexes[edge.From]} -->|\"{MermaidText(edge.Label)}\"| n{indexes[edge.To]}");
                Line("```");
                if (board.Edges.Length == 0) Line(Loc.Pick("尚未绘制连线。", "No links yet."));
            }
            Graph(false);
            Graph(true);
            if (board.Edges.Length > 0)
            {
                var counts = DeploymentRoutes.Count(board.Edges, board.Nodes.ToDictionary(n => n.Id, n => n.Location));
                Line();
                Line((Loc.English ? $"Connections · {counts.Total}  {counts.Summary}" : $"连接明细 · {counts.Total}　{counts.Summary}"));
            }
            Line();
            Line(Loc.Pick("### 工作台核对项", "### Design checks"));
            Line();
            var checks = Studio.Review(board, plan).ToArray();
            if (checks.Length == 0) Line(Loc.Pick("没有触发当前规则。上线前仍需验证环境和兼容性。", "No open checks. Verify your environment and compatibility before release."));
            foreach (var check in checks) Line("- [ ] " + check);
        }

        var (left, right) = design.Comparison();
        if (right is not null)
        {
            bool legacy = design.Groups is null;
            var name0 = Escape(left.Name);
            var name1 = Escape(right.Name);
            var short0 = legacy ? left.Id.ToUpperInvariant() : name0;
            var short1 = legacy ? right.Id.ToUpperInvariant() : name1;
            Line();
            Line(legacy ? (Loc.English ? $"## {short0} / {short1} comparison" : $"## {short0} / {short1} 对比") : (Loc.English ? $"## Comparison ({name0} / {name1})" : $"## 方案对比（{name0} / {name1}）"));
            Line();
            var diff = DesignDiff.Compare(left.Board, right.Board);
            Line((Loc.English ? $"- Shared components · {Join(diff.Shared)}" : $"- 共用组件　{Join(diff.Shared)}"));
            Line((Loc.English ? $"- Only in {short0} · {Join(diff.OnlyA)}" : $"- 仅 {short0}　{Join(diff.OnlyA)}"));
            Line((Loc.English ? $"- Only in {short1} · {Join(diff.OnlyB)}" : $"- 仅 {short1}　{Join(diff.OnlyB)}"));
            Line((Loc.English ? $"- Different locations · {Join(diff.Moved)}" : $"- 部署位置不同　{Join(diff.Moved)}"));
            string Only(string name) => legacy ? (Loc.English ? $"Links unique to {name}" : $"仅{name} 的连线") : (Loc.English ? $"Links unique to {name}" : $"仅 {name} 的连线");
            foreach (var (label, edges) in new[] { (Loc.Pick("共用的连线", "Shared links"), diff.SharedEdges), (Only(name0), diff.EdgesA), (Only(name1), diff.EdgesB) })
                Line($"- {label}　{(edges.Length == 0 ? Loc.Pick("无", "None") : string.Join(Loc.Pick("、", ", "), edges.Select(edge => Escape(Studio.EdgeText(edge)))))}");
        }
        Line();
        Line(Loc.Pick("适用方向和知识指引根据各行引用的 Jerry 开发笔记整理。购物车、连线和部署位置来自项目配置，核对项由工作台根据项目条件生成。", "Use cases and guidance summarize the linked articles in Jerry’s developer notes. Components, links and locations reflect this project. Checks are based on its requirements."));

        foreach (var group in design.AllGroups())
            Board("## " + Escape(group.Name), group.Board);
        return Finish(doc, email);
    }
}
