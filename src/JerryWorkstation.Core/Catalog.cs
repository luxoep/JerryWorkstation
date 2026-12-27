namespace JerryWorkstation.Core;

/// <summary>Stable IDs are persisted in project files. Display names may change independently.</summary>
public static class Catalog
{
    private const string Notes = "https://luxoep.github.io/zh-Hans/docs/";

    private static readonly IReadOnlyList<Technology> Clients = Array.AsReadOnly<Technology>(
    [
        new("react", "React + TypeScript", "浏览器端业务界面",
            "可复用表单、表格和接口类型，适合多页面业务系统。",
            "离线录入需另做本地存储、资源缓存与同步。", Notes + "api/full-lab"),
        new("vue", "Vue 3", "渐进式 Web 界面",
            "模板和响应式状态便于快速搭建录入、审批与查询页面。",
            "复杂流程需提前统一状态管理和组件约定。", "https://vuejs.org/guide/introduction.html"),
        new("winui", "WinUI 3", "Windows 原生客户端",
            "便于集成本地文件、扫码设备和离线任务。",
            "限 Windows 终端，需要安排客户端分发与升级。", Notes + "desktop/winui3"),
        new("flutter", "Flutter", "跨平台客户端",
            "手机和桌面可共享业务逻辑与大部分界面。",
            "扫码、推送和后台同步需按目标设备分别验证。", "https://docs.flutter.dev/")
    ]);

    private static readonly IReadOnlyList<Technology> Services = Array.AsReadOnly<Technology>(
    [
        new("aspnet", "ASP.NET Core", "C# 业务服务",
            "可沿用 .NET 的接口、验证和数据访问代码。",
            "需要维护运行环境、服务日志和发布回滚流程。", Notes + "api/start"),
        new("fastapi", "FastAPI", "Python 接口服务",
            "方便将 Python 数据处理与算法接入业务接口。",
            "耗时计算应移至后台任务，避免拖慢在线请求。", Notes + "deploy/python"),
        new("spring", "Spring Boot", "Java 业务服务",
            "适合已有 Java 团队复用企业集成与事务组件。",
            "需要维护 JVM 环境并验证内存预算。", "https://spring.io/projects/spring-boot")
    ]);

    private static readonly IReadOnlyList<Technology> Databases = Array.AsReadOnly<Technology>(
    [
        new("sqlserver", "SQL Server", "关系型数据库",
            "适合有事务、关联查询和报表需求的业务数据。",
            "上线前确认版本许可、容量和备份恢复方案。", Notes + "data/operations"),
        new("postgres", "PostgreSQL", "开源关系型数据库",
            "可在多种部署环境中处理事务、复杂查询与结构化数据。",
            "团队需具备备份恢复、索引和连接管理经验。", "https://www.postgresql.org/docs/"),
        new("sqlite", "SQLite", "嵌入式数据库",
            "单个应用进程即可管理本机数据，部署成本低。",
            "同一时刻只有一个写入者，多人写入需验证等待时间。", "https://www.sqlite.org/whentouse.html")
    ]);

    private static readonly IReadOnlyList<Technology> Hosts = Array.AsReadOnly<Technology>(
    [
        new("iis", "IIS", "Windows 站点托管",
            "可复用 Windows Server 的站点、证书和应用池管理。",
            "依赖 Windows，发布时需验证服务模块和目录权限。", Notes + "deploy/publish"),
        new("docker", "Docker", "容器化部署",
            "用镜像固定运行依赖，便于跨环境发布与回滚。",
            "需确认宿主系统与镜像兼容，并规划持久卷和日志。", Notes + "deploy/compose"),
        new("nginx", "Nginx", "反向代理与静态资源",
            "统一处理站点入口、静态资源和接口转发。",
            "应用服务仍需单独运行，并配置进程守护。", Notes + "deploy/proxy")
    ]);

    public static IReadOnlyList<Technology> Options(Layer layer) => layer switch
    {
        Layer.Client => Clients,
        Layer.Service => Services,
        Layer.Data => Databases,
        Layer.Host => Hosts,
        _ => throw new ArgumentOutOfRangeException(nameof(layer))
    };

    public static string Label(Layer layer) => layer switch
    {
        Layer.Client => "客户端",
        Layer.Service => "服务端",
        Layer.Data => "数据库",
        Layer.Host => "部署环境",
        _ => throw new ArgumentOutOfRangeException(nameof(layer))
    };

    public static Technology Get(Layer layer, string id) =>
        Options(layer).FirstOrDefault(option => option.Id == id)
        ?? throw new ArgumentException($"找不到{Label(layer)}技术「{id}」。", nameof(id));
}
