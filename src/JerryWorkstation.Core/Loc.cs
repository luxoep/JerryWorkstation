namespace JerryWorkstation.Core;

/// <summary>One language per running workspace. Never translate IDs or stored project text.</summary>
public static class Loc
{
    public const string Chinese = "zh-CN";
    public const string EnglishUS = "en-US";
    public static bool English { get; private set; }
    public static string Language => English ? EnglishUS : Chinese;
    public static void SetLanguage(string? code) => English = code is EnglishUS or "en";
    public static string Pick(string chinese, string english) => English ? english : chinese;

    // Keep the original zone keys for grouping, comparison and old SQLite documents.
    public static string Place(string value) => !English ? value : value switch
    {
        Studio.Unassigned => "Unassigned",
        "浏览器" => "Browser",
        "应用服务器" => "Application server",
        "数据库服务器" => "Database server",
        "Windows 终端" => "Windows device",
        "容器主机" => "Container host",
        "反向代理服务器" => "Reverse proxy",
        "本机" => "Local device",
        "开发工作站" => "Development PC",
        "测试环境" => "Test environment",
        _ => value
    };
}
