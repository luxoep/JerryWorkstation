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
        return names.Length > 0 ? string.Join("、", names) : "无";
    }

    public static string Render(ProjectPlan plan, string? email)
    {
        var design = Studio.Upgrade(plan).Design!;
        var doc = new StringBuilder();
        void Line(string text = "") => doc.AppendLine(text);
        Line($"# {Escape(plan.Name)} · 技术选型方案");
        Line();
        Line($"Jerry Workstation · Professional · {DateTime.Today:yyyy-MM-dd}");
        Line();
        Line("## 项目需求");
        Line();
        Line($"预计 {plan.Users} 人使用，{(plan.Intranet ? "仅限内网访问" : "未限定内网")}，{(plan.WindowsServer ? "已有 Windows Server" : "未确认 Windows Server")}。");
        Line();
        foreach (var (label, on) in new[] { ("手机访问",plan.Mobile),("离线操作",plan.Offline),("实时更新",plan.Realtime) })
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
            if (board.Nodes.Length == 0) { Line("此方案尚未添加组件。"); return; }
            Line("| 组件 | 适用方向 | 知识指引 | 原文出处 | 部署位置 |");
            Line("| --- | --- | --- | --- | --- |");
            foreach (var node in board.Nodes)
            {
                var info = Studio.Info(node.Id);
                var link = info.Url.Length == 0 ? "未收录" : $"[{Escape(info.ArticleTitle)}]({info.Url})";
                Line($"| {Escape(info.Name)} | {Escape(info.Direction)} | {Escape(info.Guidance)} | {link} | {Escape(node.Location)} |");
            }

            void Graph(bool topology)
            {
                Line();
                Line(topology ? "### 部署拓扑" : "### 架构连线");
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
                        Line($"    subgraph g{group++}[\"{MermaidText(zone.Key)}\"]");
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
                if (board.Edges.Length == 0) Line("尚未绘制连线。");
            }
            Graph(false);
            Graph(true);
            if (board.Edges.Length > 0)
            {
                var counts = DeploymentRoutes.Count(board.Edges, board.Nodes.ToDictionary(n => n.Id, n => n.Location));
                Line();
                Line($"连接明细 · {counts.Total}　{counts.Summary}");
            }
            Line();
            Line("### 工作台核对项");
            Line();
            var checks = Studio.Review(board, plan).ToArray();
            if (checks.Length == 0) Line("没有触发当前规则。上线前仍需验证环境和兼容性。");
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
            Line(legacy ? $"## {short0} / {short1} 对比" : $"## 方案对比（{name0} / {name1}）");
            Line();
            var diff = DesignDiff.Compare(left.Board, right.Board);
            Line($"- 共用组件　{Join(diff.Shared)}");
            Line($"- 仅 {short0}　{Join(diff.OnlyA)}");
            Line($"- 仅 {short1}　{Join(diff.OnlyB)}");
            Line($"- 部署位置不同　{Join(diff.Moved)}");
            string Only(string name) => legacy ? $"仅{name} 的连线" : $"仅 {name} 的连线";
            foreach (var (label, edges) in new[] { ("共用的连线", diff.SharedEdges), (Only(name0), diff.EdgesA), (Only(name1), diff.EdgesB) })
                Line($"- {label}　{(edges.Length == 0 ? "无" : string.Join("、", edges.Select(edge => Escape(Studio.EdgeText(edge)))))}");
        }
        Line();
        Line("适用方向和知识指引根据各行引用的 Jerry 开发笔记整理。购物车、连线和部署位置来自项目配置，核对项由工作台根据项目条件生成。");

        foreach (var group in design.AllGroups())
            Board("## " + Escape(group.Name), group.Board);
        return Finish(doc, email);
    }
}
