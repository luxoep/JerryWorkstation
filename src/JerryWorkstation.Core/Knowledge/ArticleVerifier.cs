using System.Net;
using System.Text.RegularExpressions;

namespace JerryWorkstation.Core;

public static class ArticleVerifier
{
    private static readonly HttpClient Client = new(new HttpClientHandler
    {
        AllowAutoRedirect = false, AutomaticDecompression = DecompressionMethods.All
    }) { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 4_194_304 };

    public static IReadOnlyDictionary<string, string[]> Evidence { get; } = new Dictionary<string, string[]>
    {
        ["react"] = ["筛选、分页、编辑弹窗", "分页对象"],
        ["aspnet"] = ["ASP.NET Core Web API", "Swagger 调试"],
        ["sqlserver"] = ["Version 为并发版本", "逻辑读取"],
        ["winui"] = ["NavigationView", "Frame 缓存策略"],
        ["docker"] = ["SDK 构建环境", "健康接口"],
        ["iis"] = ["绑定站点和权限", "健康检查返回 JSON"],
        ["fastapi"] = ["Pydantic v2", "Depends 依赖注入"],
        ["nginx"] = ["代理保留前缀和移除前缀", "健康检查误报"],
        ["tauri"] = ["Rust 校验输入", "PDFium"],
        ["winforms"] = ["非 UI 线程更新控件", "GDI+ 绘图"],
        ["rtkquery"] = ["标签与缓存失效", "自动重新获取"],
        ["signalr"] = ["Hub 广播", "缓存失效"],
        ["express"] = ["隔离路由与参数模型", "开发代理"],
        ["efcore"] = ["一条笔记有多条修订", "SaveChanges 与跟踪状态"],
        ["mongodb"] = ["嵌入文档", "常用聚合阶段"],
        ["sqlite"] = ["sqlite:///", "test.db"],
        ["compose"] = ["服务名访问 API", "服务与数据卷"],
        ["vite"] = ["模块路径别名", "子路径发布"],
        ["swagger"] = ["单独请求文档", "调用真实 API"],
        ["playwright"] = ["Chromium", "Locator 定位"],
        ["xunit"] = ["测试宿主与 HTTP 断言", "application/json"],
        ["git"] = ["暂存区", "Tag 标签"],
        ["closedxml"] = ["前导零", "内存回读"],
        ["ortools"] = ["可选区间", "AddNoOverlap"],
        ["lightgbm"] = ["ActualEngineeringHours", "LightGBM 残差验证"],
        ["onnx"] = ["InferenceSession", "命名实体识别模型"],
        ["lucene"] = ["可运行的内存索引", "索引更新与检索"],
        ["rag"] = ["分词与向量", "从召回到回答"],
        ["router"] = ["React Router v8", "react-router-dom 已移除"],
        ["jwt"] = ["HS256 与 RS256", "JWT 验证参数"],
        ["adonet"] = ["参数化查询", "SqlBulkCopy 批量写入"],
        ["pdm"] = ["先确定要处理的版本", "桌面集成边界"]
    };

    // Only a vetted catalog ID enters this path. No user text, deployment names or project data is sent.
    public static async Task<bool> MatchesAsync(string id, CancellationToken cancellation)
    {
        var info = Knowledge.Get(id);
        var uri = new Uri(info.Url);
        if (uri.Scheme != "https" || uri.Host != "luxoep.github.io" || !uri.AbsolutePath.StartsWith("/zh-Hans/docs/",StringComparison.Ordinal))
            return false;
        using var response = await Client.GetAsync(uri.GetLeftPart(UriPartial.Path),cancellation).ConfigureAwait(false);
        if (response.StatusCode != HttpStatusCode.OK || response.Content.Headers.ContentType?.MediaType != "text/html") return false;
        var source = await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false);
        var article = Regex.Match(source, @"(?s)<article\b[^>]*>(.*?)</article>", RegexOptions.None, TimeSpan.FromSeconds(1));
        if (!article.Success) return false;
        var parts = Regex.Match(article.Groups[1].Value, @"(?s)<h1\b[^>]*>(.*?)</h1>(.*)");
        if (!parts.Success || Plain(parts.Groups[1].Value) != info.ArticleTitle) return false;
        var body = parts.Groups[2].Value;
        if (uri.Fragment.Length > 0)
        {
            var heading = Regex.Escape(Uri.UnescapeDataString(uri.Fragment[1..]));
            var section = Regex.Match(body, $@"(?s)<h2\b[^>]*id=""{heading}""[^>]*>(.*?)(?=<h2\b|$)");
            if (!section.Success) return false;
            body = section.Groups[1].Value;
        }
        var content = Plain(body);
        return Evidence[id].All(term => content.Contains(term,StringComparison.Ordinal));
    }

    private static string Plain(string html) =>
        Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " ")).Replace("\u200b",""), @"\s+", " ").Trim();
}
