using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using JerryWorkstation.Core;

Console.OutputEncoding = Encoding.UTF8;
const string Root = "https://luxoep.github.io";
const string Index = Root + "/zh-Hans/docs/intro";
var snippets = ArticleVerifier.Evidence;
var icons = new Dictionary<string, string>
{
    ["前端"] = "Client", ["API"] = "Service", ["后端"] = "Service", ["数据库"] = "Data",
    ["桌面端"] = "Client", ["部署"] = "Host", ["AI 与检索"] = "Tool", ["开发工具"] = "Tool"
};
var catalog = Knowledge.All;
var ledger = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Knowledge.md"));
Check(catalog.Take(6).Select(x => x.Id).SequenceEqual(["react", "aspnet", "sqlserver", "winui", "docker", "iis"]),
    "Unexpected home order.");
Check(!Knowledge.TryGet("missing", out _), "Unknown ID resolved to a supported component.");
Check(catalog.Count == 32, "Expected 32 curated components.");
Check(catalog.Count == snippets.Count && catalog.DistinctBy(x => x.Url).Count() == catalog.Count, "Duplicate or missing record.");
foreach (var c in catalog)
{
    Check(snippets.ContainsKey(c.Id) && Knowledge.Get(c.Id) == c && Knowledge.TryGet(c.Id, out var info) && info == c,
        $"ID mismatch: {c.Id}");
    Check(c.Icon == icons[c.Category] && c.Direction.Length is >= 16 and <= 40, $"Presentation mismatch: {c.Id}");
    Check(new[] { c.Name, c.Guidance, c.ArticleTitle, c.Environment }.All(field => !string.IsNullOrWhiteSpace(field)),
        $"Missing field: {c.Id}");
    Check(c.Url.StartsWith(Root + "/zh-Hans/docs/", StringComparison.Ordinal), $"Unexpected origin: {c.Id}");
    Check(ledger.Any(row => row.StartsWith($"| {c.Name} | {c.Category} | {c.Direction} | [{c.ArticleTitle}", StringComparison.Ordinal)
        && row.EndsWith($"]({c.Url}) |", StringComparison.Ordinal)), $"Source ledger mismatch: {c.Id}");
}
Console.WriteLine($"PASS  {catalog.Count} components, {icons.Count} categories, home order, ID lookup and metadata");
foreach (var lang in new[] { Loc.EnglishUS, Loc.Chinese })
{
    Loc.SetLanguage(lang);
    var ordered = Knowledge.Categories.SelectMany(category => Knowledge.Search("", category)).ToArray();
    Check(ordered.Length == 32 && ordered.Select(x => x.Id).Distinct().Count() == 32 &&
          ordered.SequenceEqual(Knowledge.Search(" ")), "Category coverage or sort order");
    Check(Knowledge.Categories.Select(x => Knowledge.Search("", x).Count()).SequenceEqual([4,6,4,3,4,4,4,3]),
        "Unexpected category counts");
    foreach (var original in catalog)
    {
        var c = Knowledge.Get(original.Id);
        Check(original.ArticleTitle == c.ArticleTitle && original.Url == c.Url && original.Environment == c.Environment,
            "Locale changed source or placement key");
        if (Loc.English) Check(!Regex.IsMatch(c.Name + c.Direction + c.Guidance + c.Category, @"[\u4E00-\u9FFF]"), c.Id);
    }
    Check(Knowledge.Search("前端 react").Any(x => x.Id == "react") &&
          Knowledge.Search("FRONTEND react").Any(x => x.Id == "react") &&
          Knowledge.Search("后端 EF").Any(x => x.Id == "efcore") &&
          Knowledge.Search("数据库 sqlite").Any(x => x.Id == "sqlite") &&
          Knowledge.Search("接口", "API").Count() == 6, "Bilingual lookup");
}
Console.WriteLine("PASS  Both languages, eight categories, bilingual search and stable sources");
if (args.Length == 0)
    return;
if (args is not ["--live"])
    throw new ArgumentException("Only --live is supported.");

using var client = new HttpClient(new HttpClientHandler
{
    AllowAutoRedirect = false, AutomaticDecompression = DecompressionMethods.All
}) { Timeout = TimeSpan.FromSeconds(25) };
var index = await Fetch(Index);
var indexed = Regex.Matches(index, @"<a\b[^>]*href=""([^""]+)""")
    .Select(match => WebUtility.HtmlDecode(match.Groups[1].Value)).ToHashSet();
var articles = new Dictionary<string, string>();
foreach (var c in catalog)
{
    var uri = new Uri(c.Url);
    Check(indexed.Contains(uri.AbsolutePath), $"{c.Id} is missing from the articles index.");
    var url = uri.GetLeftPart(UriPartial.Path);
    if (!articles.TryGetValue(url, out var article))
        articles.Add(url, article = await Fetch(url));
    var content = Regex.Match(article, @"(?s)<h1\b[^>]*>(.*?)</h1>(.*)");
    Check(content.Success && Plain(content.Groups[1].Value) == c.ArticleTitle,
        $"Changed title: {url} ({Plain(content.Groups[1].Value)})");
    var body = content.Groups[2].Value;
    if (uri.Fragment.Length > 0)
    {
        var anchor = Uri.UnescapeDataString(uri.Fragment[1..]);
        var section = Regex.Match(body, $@"(?s)<h2\b[^>]*id=""{Regex.Escape(anchor)}""[^>]*>(.*?)(?=<h2\b|$)");
        Check(section.Success, $"Missing heading {anchor}: {url}");
        body = section.Groups[1].Value;
    }
    var text = Plain(body);
    foreach (var snippet in snippets[c.Id])
        Check(text.Contains(snippet, StringComparison.Ordinal), $"Missing text: {snippet} in {c.Url}");
    Check(await ArticleVerifier.MatchesAsync(c.Id,CancellationToken.None), $"Client source verification failed: {c.Id}");
    Console.WriteLine($"PASS  {c.Id,-12} {c.ArticleTitle}  ({string.Join(" / ", snippets[c.Id])})");
}
Console.WriteLine($"PASS  {articles.Count} pages + index, {catalog.Count} destinations, {snippets.Values.Sum(s => s.Length)} text checks");

async Task<string> Fetch(string url)
{
    using var response = await client.GetAsync(url);
    Check(response.StatusCode == HttpStatusCode.OK && response.Content.Headers.ContentType?.MediaType == "text/html",
        $"Expected 200 HTML, got {response.StatusCode} for {url}");
    var source = await response.Content.ReadAsStringAsync();
    var article = Regex.Match(source, @"(?s)<article\b[^>]*>(.*?)</article>");
    Check(article.Success, $"No article body: {url}");
    return article.Groups[1].Value;
}

static string Plain(string html)
{
    var text = WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " ")).Replace("\u200b", "");
    return Regex.Replace(text, @"\s+", " ").Trim();
}

static void Check(bool valid, string message)
{
    if (!valid) throw new InvalidDataException(message);
}
