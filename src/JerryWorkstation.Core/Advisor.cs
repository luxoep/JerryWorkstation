namespace JerryWorkstation.Core;

public static class Advisor
{
    /// <summary>Replace all four choices only when the operator requests a fresh recommendation.</summary>
    public static ProjectPlan Recommend(ProjectPlan plan) => plan with
    {
        Choices = Enum.GetValues<Layer>().ToDictionary(layer => layer, layer => DefaultId(plan, layer))
    };

    private static string DefaultId(ProjectPlan plan, Layer layer) => layer switch
    {
        Layer.Client when plan.Offline && plan.Mobile => "flutter",
        Layer.Client when plan.Offline => "winui",
        Layer.Client => "react",
        Layer.Service => "aspnet",
        Layer.Data when plan.Users == 1 => "sqlite",
        Layer.Data when plan.WindowsServer => "sqlserver",
        Layer.Data => "postgres",
        Layer.Host => plan.WindowsServer ? "iis" : "docker",
        _ => throw new ArgumentOutOfRangeException(nameof(layer))
    };

    public static Technology Selected(ProjectPlan plan, Layer layer) =>
        Catalog.Get(layer, plan.Choices.TryGetValue(layer, out var id) ? id : DefaultId(plan, layer));

    public static string Reason(ProjectPlan plan, Layer layer)
    {
        var technology = Selected(plan, layer);
        return technology.Id switch
        {
            "react" or "vue" when plan.Mobile => "手机和电脑可共用响应式页面，需实测小屏输入和触控操作。",
            "react" or "vue" when plan.Intranet => "内网终端通过浏览器访问，更新站点即可统一发布新版本。",
            "winui" when plan.Offline => "若现场使用 Windows 终端，可在本机暂存录入，联网后再提交。",
            "flutter" when plan.Mobile && plan.Offline => "可在手机端暂存离线记录，并与桌面端共享同步逻辑。",
            "aspnet" when plan.Realtime => "可通过 SignalR 推送状态变化，复用现有 C# 业务模型。",
            "aspnet" when Selected(plan, Layer.Host).Id == "iis" && plan.WindowsServer
                => "可复用 Windows 服务器与 IIS 发布流程，集中处理业务校验和权限。",
            "sqlserver" when plan.WindowsServer => "可沿用 Windows 环境的数据库管理流程，以事务处理多人业务操作。",
            "postgres" when !plan.WindowsServer => "不依赖既有 Windows 环境，可为多端访问提供统一的事务存储。",
            "sqlite" when plan.Users == 1 => "单人使用时可先让服务读写本机数据库文件，减少独立数据库运维。",
            "iis" when plan.WindowsServer => "利用已有 Windows Server 管理站点、应用池和发布目录。",
            "docker" when !plan.WindowsServer => "将服务和依赖打包为镜像，便于在新主机复现部署环境。",
            _ => technology.Benefit
        };
    }

    /// <summary>Review the actual selection without updating stored choices.</summary>
    public static IReadOnlyList<Finding> Evaluate(ProjectPlan plan)
    {
        var client = Selected(plan, Layer.Client).Id;
        var service = Selected(plan, Layer.Service).Id;
        var database = Selected(plan, Layer.Data).Id;
        var host = Selected(plan, Layer.Host).Id;
        var findings = new List<Finding>();

        if (client == "winui" && plan.Mobile)
            findings.Add(new(Severity.Conflict, "手机端缺少入口",
                "WinUI 3 仅支持 Windows。改用响应式 Web 或 Flutter，或另建手机端。", Layer.Client));

        if (host == "iis" && !plan.WindowsServer)
            findings.Add(new(Severity.Conflict, "IIS 缺少宿主",
                "当前未提供 Windows Server。补充 Windows 主机，或改用 Docker 等部署方案。", Layer.Host));

        if (host == "iis" && service != "aspnet")
            findings.Add(new(Severity.Warning, "需要独立服务进程",
                "由 IIS 转发请求，单独启动业务服务并配置进程守护。", Layer.Host));

        if (database == "sqlite" && plan.Users > 1)
            findings.Add(new(Severity.Warning, "评估并发写入",
                "SQLite 写入会排队。用真实负载验证等待时间，频繁并发写入时考虑独立数据库。", Layer.Data));

        if (plan.Offline)
        {
            var storage = client is "react" or "vue"
                ? "用 Service Worker 缓存界面，IndexedDB 暂存待提交记录。"
                : "在终端用 SQLite 暂存待提交记录。";
            findings.Add(new(Severity.Warning, "离线同步与冲突",
                storage + "恢复连接后按操作编号去重，版本冲突交由用户确认。", Layer.Client));
        }

        if (plan.Realtime)
        {
            var transport = service == "aspnet" ? "SignalR" : "WebSocket";
            findings.Add(new(Severity.Info, "实时更新",
                $"使用 {transport} 推送变更，断线重连时按版本拉取错过的记录。", Layer.Service));
        }

        if (client == "winui" && !plan.Mobile)
            findings.Add(new(Severity.Info, "核对终端系统",
                "确认操作台均使用 Windows，并在现场设备上测试安装和升级。", Layer.Client));
        else if (plan.Intranet && plan.Mobile)
            findings.Add(new(Severity.Info, "手机访问内网",
                "在现场无线网络中验证手机能否访问内部域名和业务接口。", Layer.Host));
        else
            findings.Add(new(Severity.Info, plan.Intranet ? "内网访问" : "外部访问",
                plan.Intranet ? "在普通员工电脑上验证内部域名解析和站点访问。"
                              : "从外部网络验证站点入口、接口访问和断线恢复。", Layer.Host));

        if (plan.Users > 1)
            findings.Add(new(Severity.Info, "高峰负载",
                $"预计 {plan.Users} 人使用。按高峰同时操作人数测试查询和写入延迟。", Layer.Data));
        else
            findings.Add(new(Severity.Info, "恢复演练",
                "在另一台设备上恢复备份，核对业务记录与附件。", Layer.Data));

        return findings;
    }
}
