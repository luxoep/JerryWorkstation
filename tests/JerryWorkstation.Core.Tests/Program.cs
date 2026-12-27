using System.Text;
using JerryWorkstation.Core;

var project = new ProjectPlan { Notes = "仓管员扫码收货，库管主管核对异常入库记录。" };
var sample = Advisor.Recommend(project with { Offline = true, Mobile = true, Realtime = true });
if (args is ["--sample", var output])
{
    Console.WriteLine(await MarkdownExporter.ExportAsync(sample, output));
    return;
}

var defaults = Advisor.Recommend(project);
var layers = Enum.GetValues<Layer>();
Check(project.Choices.Count == 0, "Recommendation mutated the original project.");
Check(layers.Select(layer => defaults.Choices[layer]).SequenceEqual(["react", "aspnet", "sqlserver", "iis"]),
    "Unexpected enterprise default.");
Check(Advisor.Evaluate(defaults).All(item => item.Severity == Severity.Info), "Unexpected default warning.");
Check(Advisor.Selected(project, Layer.Client).Id == "react", "Missing choice had no fallback.");
foreach (var layer in layers)
{
    var entries = Catalog.Options(layer);
    Check(entries.Count >= 3 && entries.DistinctBy(t => t.Id).Count() == entries.Count, "Invalid catalog.");
    foreach (var tech in entries)
        Check(Catalog.Get(layer, tech.Id) == tech && tech.Benefit.Length > 0 && tech.Tradeoff.Length > 0,
            "Incomplete catalog entry.");
}

var manual = defaults with { Choices = new(defaults.Choices) { [Layer.Client] = "winui" } };
var changed = manual with { Mobile = true, WindowsServer = false };
Check(Advisor.Evaluate(changed).Count(item => item.Severity == Severity.Conflict) == 2, "Missing conflicts.");
var recommended = Advisor.Recommend(changed);
Check(recommended.Choices[Layer.Host] == "docker" && recommended.Choices[Layer.Data] == "postgres",
    "Windows-free recommendation failed.");
Check(Advisor.Evaluate(recommended).All(item => item.Severity != Severity.Conflict), "Conflicts not resolved.");
var report = MarkdownExporter.Render(changed);
Check(report.Contains("方案待调整") && report.Contains("WinUI 3") && report.Contains("IIS 缺少宿主"),
    "Export did not reflect the reviewed plan.");
Check(changed.Choices[Layer.Client] == "winui" && defaults.Choices[Layer.Client] == "react", "Overwrote manual choice.");
Check(Advisor.Recommend(project with { Users = 1 }).Choices[Layer.Data] == "sqlite", "Single-user recommendation.");
Check(sample.Choices[Layer.Client] == "flutter" && MarkdownExporter.Render(sample).Contains("本机 SQLite"),
    "Mobile offline selection.");
var web = defaults with { Offline = true, Realtime = true };
Check(MarkdownExporter.Render(web).Contains("IndexedDB") && MarkdownExporter.Render(web).Contains("SignalR"),
    "Offline Web or live updates missing.");

var combinations = 0;
foreach (var users in new[] { 1, 50 })
for (var flags = 0; flags < 32; flags++)
{
    var variant = project with
    {
        Users = users, Intranet = (flags & 1) != 0, WindowsServer = (flags & 2) != 0,
        Offline = (flags & 4) != 0, Mobile = (flags & 8) != 0, Realtime = (flags & 16) != 0
    };
    Check(Advisor.Evaluate(Advisor.Recommend(variant)).All(f => f.Severity != Severity.Conflict),
        "Conflict in automatic selection.");
    foreach (var client in Catalog.Options(Layer.Client))
    foreach (var service in Catalog.Options(Layer.Service))
    foreach (var data in Catalog.Options(Layer.Data))
    foreach (var host in Catalog.Options(Layer.Host))
    {
        var plan = variant with
        {
            Choices = new()
            {
                [Layer.Client] = client.Id, [Layer.Service] = service.Id,
                [Layer.Data] = data.Id, [Layer.Host] = host.Id
            }
        };
        var items = Advisor.Evaluate(plan);
        Check(items.Count(f => f.Severity == Severity.Info) is >= 2 and <= 3, "Missing review steps.");
        Check(layers.All(l => !string.IsNullOrWhiteSpace(Advisor.Reason(plan, l))), "Missing rationale.");
        Check((items.Any(f => f.Severity == Severity.Conflict && f.Layer == Layer.Client))
            == (plan.Mobile && client.Id == "winui"), "Incorrect mobile conflict.");
        Check((items.Any(f => f.Severity == Severity.Conflict && f.Layer == Layer.Host))
            == (!plan.WindowsServer && host.Id == "iis"), "Incorrect host conflict.");
        Check((items.Any(f => f.Severity == Severity.Warning && f.Layer == Layer.Data))
            == (plan.Users > 1 && data.Id == "sqlite"), "Incorrect write contention warning.");
        combinations++;
    }
}
Console.WriteLine($"PASS  {combinations} manual combinations, 64 automatic profiles, catalog and overrides");

var special = project with
{
    Name = "..\\CON.txt/库存? : * | <门店> \"🧪\"\n# another heading",
    Notes = "入库 A & B\n<script>alert(1)</script>\r\n```\n[x](file:///c:/secret)\n## Section"
};
var markdown = MarkdownExporter.Render(special);
Check(!markdown.Contains("@") && markdown.Contains("入库 A &amp; B") && markdown.Contains("&lt;script&gt;"),
    "User text was not escaped or contact leaked.");
Check(!markdown.Contains("\n# another heading") && !markdown.Contains("[x](file:")
    && markdown.Split("```").Length == 3, "User text changed document structure.");
Check(MarkdownExporter.Render(special, "user@example.com").Contains("user@example.com"), "Contact opt-in failed.");
var folder = Path.Combine(Path.GetTempPath(), "JerryWorkstationTests-" + Guid.NewGuid().ToString("N"));
try
{
    var first = await MarkdownExporter.ExportAsync(special, folder);
    var bytes = await File.ReadAllBytesAsync(first);
    Check(new UTF8Encoding(false, true).GetString(bytes) == markdown, "Export is not UTF-8 or differs from preview.");
    await File.WriteAllTextAsync(first, "original file");
    var files = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => MarkdownExporter.ExportAsync(special, folder)));
    Check(await File.ReadAllTextAsync(first) == "original file", "Existing file overwritten.");
    Check(files.Distinct().Count() == files.Length && Directory.GetFiles(folder).Length == 9, "Collision or orphan.");
    foreach (var path in files)
        Check(Path.GetDirectoryName(path) == folder && Path.GetExtension(path) == ".md" &&
            await File.ReadAllTextAsync(path) == markdown, "Invalid export.");
    var longName = "CON." + new string('长', 91) + "🚀测试";
    var pathLong = await MarkdownExporter.ExportAsync(project with { Name = longName }, folder);
    Check(!Path.GetFileName(pathLong).Contains('\uFFFD'), "Truncated a surrogate pair.");
    var draft = Advisor.Recommend(project);
    var pending = MarkdownExporter.ExportAsync(draft, folder);
    draft.Choices[Layer.Client] = "flutter";
    Check((await File.ReadAllTextAsync(await pending)).Contains("React + TypeScript"), "Export mutated after click.");
}
finally
{
    if (Directory.Exists(folder))
        Directory.Delete(folder, recursive: true);
}
Console.WriteLine("PASS  Markdown, UTF-8, special characters, optional contact, long names and 8 concurrent exports");

CanvasHistoryTests.Run();

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
