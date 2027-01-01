using System.Text;

namespace JerryWorkstation.Core;

public static class MarkdownExporter
{
    public static string Render(ProjectPlan plan, string? email = null)
    {
        if (plan.Design != null || Loc.English) return DesignReport.Render(Studio.Upgrade(plan), email);
        var layers = Enum.GetValues<Layer>();
        var selected = layers.ToDictionary(layer => layer, layer => Advisor.Selected(plan, layer));
        var findings = Advisor.Evaluate(plan);
        var conflicts = findings.Count(item => item.Severity == Severity.Conflict);
        var warnings = findings.Count(item => item.Severity == Severity.Warning);
        var name = string.IsNullOrWhiteSpace(plan.Name) ? "未命名项目" : Escape(plan.Name);
        var doc = new StringBuilder();
        doc.AppendLine($"# {name} · 技术选型方案").AppendLine();
        doc.AppendLine($"Jerry Workstation · Professional · {DateTime.Today:yyyy-MM-dd}");
        doc.AppendLine();
        if (conflicts > 0)
            doc.AppendLine($"> **方案待调整**　现有 {conflicts} 项冲突，请先处理下方标记为冲突的事项。");
        else if (warnings > 0)
            doc.AppendLine($"> 当前规则未发现冲突，另有 {warnings} 项风险需评估。上线前仍需按实际环境验证。");
        else
            doc.AppendLine("> 当前规则未发现冲突。上线前请按实际环境完成下方验证事项。");

        doc.AppendLine().AppendLine("## 项目需求").AppendLine();
        doc.AppendLine($"- 预计用户数　{plan.Users} 人");
        doc.AppendLine($"- 访问范围　{(plan.Intranet ? "内网" : "允许外部访问")}");
        doc.AppendLine($"- 现有 Windows Server　{YesNo(plan.WindowsServer)}");
        doc.AppendLine($"- 手机访问　{YesNo(plan.Mobile)}");
        doc.AppendLine($"- 离线操作　{YesNo(plan.Offline)}");
        doc.AppendLine($"- 实时更新　{YesNo(plan.Realtime)}");
        if (!string.IsNullOrWhiteSpace(plan.Notes))
        {
            doc.AppendLine().AppendLine("**业务说明**").AppendLine();
            var lines = plan.Notes.Trim().ReplaceLineEndings("\n").Split('\n');
            doc.Append("> ").AppendLine(string.Join("<br>", lines.Select(Escape)));
        }

        doc.AppendLine().AppendLine("## 方案架构").AppendLine();
        doc.AppendLine("```mermaid").AppendLine("flowchart LR");
        doc.AppendLine($"    client[\"{selected[Layer.Client].Name}\"] -->|业务请求| api[\"{selected[Layer.Service].Name}\"]");
        doc.AppendLine($"    api -->|读写| db[(\"{selected[Layer.Data].Name}\")]");
        doc.AppendLine($"    host[\"{selected[Layer.Host].Name}\"] -.->|托管或转发| api");
        if (plan.Offline)
        {
            var storage = selected[Layer.Client].Id is "react" or "vue" ? "IndexedDB" : "SQLite";
            doc.AppendLine($"    client <-->|暂存与同步| cache[(\"本机 {storage}\")]");
        }
        if (plan.Realtime)
            doc.AppendLine("    api -->|实时推送| client");
        doc.AppendLine("```");

        doc.AppendLine().AppendLine("## 选型依据").AppendLine();
        doc.AppendLine("| 层级 | 技术与参考资料 | 选择理由 | 使用限制 |");
        doc.AppendLine("| --- | --- | --- | --- |");
        foreach (var layer in layers)
        {
            var technology = selected[layer];
            var link = technology.Url is null ? technology.Name : $"[{technology.Name}]({technology.Url})";
            doc.AppendLine($"| {Catalog.Label(layer)} | {link} | {Advisor.Reason(plan, layer)} | {technology.Tradeoff} |");
        }

        doc.AppendLine().AppendLine("## 风险与验证事项").AppendLine();
        foreach (var item in findings)
        {
            var label = item.Severity switch
            {
                Severity.Conflict => "冲突",
                Severity.Warning => "风险",
                _ => "验证"
            };
            doc.AppendLine($"- [ ] **{label} · {item.Title}**　{item.Detail}");
        }
        return Finish(doc, email);
    }

    private static string YesNo(bool value) => value ? "是" : "否";

    // Treat user text as literal content, including notes which resemble links or code blocks.
    internal static string Finish(StringBuilder doc, string? email)
    {
        if (!string.IsNullOrWhiteSpace(email))
            doc.AppendLine().AppendLine(Loc.Pick("## 联系作者", "## Contact the author")).AppendLine().AppendLine(Escape(email));
        return doc.ToString();
    }

    internal static string Escape(string value)
    {
        var text = new StringBuilder();
        foreach (var c in value.Trim().ReplaceLineEndings(" "))
        {
            switch (c)
            {
                case '&': text.Append("&amp;"); break;
                case '<': text.Append("&lt;"); break;
                case '>': text.Append("&gt;"); break;
                default:
                    if ("\\`*_{}[]|~#".Contains(c))
                        text.Append('\\');
                    if (!char.IsControl(c)) text.Append(c);
                    break;
            }
        }
        return text.ToString();
    }

    public static Task<string> ExportAsync(ProjectPlan plan, string folder, string? email = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        plan = plan.Snapshot();
        return Task.Run(() =>
        {
            var text = Render(plan, email);
            var directory = Directory.CreateDirectory(folder).FullName;
            var stem = FileStem(plan.Name);
            var tempPath = Path.Combine(directory, Path.GetRandomFileName());
            // Stage the entire document first. Publishing with Move avoids a race between
            // checking for a duplicate and overwriting a file created by another export.
            var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (stream)
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                    writer.Write(text);
                for (var i = 1; ; i++)
                {
                    var file = i == 1 ? $"{stem}.md" : $"{stem} ({i}).md";
                    var target = Path.Combine(directory, file);
                    try
                    {
                        File.Move(tempPath, target);
                        return target;
                    }
                    catch (IOException) when (File.Exists(target) || Directory.Exists(target))
                    {
                        // Continue with the next available suffix.
                    }
                }
            }
            finally
            {
                File.Delete(tempPath);
            }
        });
    }

    private static string FileStem(string name)
    {
        var stem = new StringBuilder();
        foreach (var rune in name.Trim().EnumerateRunes())
        {
            if (stem.Length + rune.Utf16SequenceLength > 96)
                break;
            var invalid = Rune.IsControl(rune) || (rune.IsAscii && "<>:\"/\\|?*".Contains((char)rune.Value));
            stem.Append(invalid ? "_" : rune.ToString());
        }
        var value = stem.ToString().Trim(' ', '.');
        return Loc.Pick("技术选型方案 - ", "Technology selection - ") + (value.Length == 0 ? Loc.Pick("未命名项目", "Untitled project") : value);
    }
}
