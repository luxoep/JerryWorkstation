using System.Diagnostics.CodeAnalysis;

namespace JerryWorkstation.Core;

public sealed record ComponentInfo(
    string Id, string Name, string Category, string Direction, string Guidance,
    string ArticleTitle, string Url, string Icon, string Environment);

public static partial class Knowledge
{
    private const string Notes = "https://luxoep.github.io/zh-Hans/docs/";

    // The workbench provides the use case and editable deployment suggestion.
    // Guidance summarizes the linked article. IDs also identify saved graph nodes.
    private static readonly IReadOnlyList<ComponentInfo> Chinese = Array.AsReadOnly<ComponentInfo>(
    [
        new("react", "React", "前端",
            "搭建带筛选、分页和编辑弹窗的业务管理页面。",
            "学生管理示例对照数组与分页响应，说明如何让列表读取与接口格式一致。",
            "React + Web API 完整联调 · 学生管理", Notes + "api/full-lab", "Client", "浏览器"),
        new("aspnet", "ASP.NET Core", "API",
            "用 C# 为客户端提供查询、录入和更新接口。",
            "从控制器模板创建项目，在 Program.cs 中注册服务和路由，再用 Swagger 调试请求。",
            "Web API · Controller 与 Swagger", Notes + "api/start", "Service", "应用服务器"),
        new("sqlserver", "SQL Server", "数据库",
            "存放有外键关系、事务和并发更新要求的业务记录。",
            "以笔记与修订记录示范外键约束、版本检查和索引设计，并比较查询的逻辑读取量。",
            "SQL Server · 表设计、索引与事务", Notes + "data/design", "Data", "数据库服务器"),
        new("winui", "WinUI 3", "桌面端",
            "构建需要多页面导航和状态保留的 Windows 工具。",
            "菜单选择交给 NavigationView，页面切换交给 Frame。跨重启的数据需单独保存。",
            "WinUI 3 · 窗口与导航", Notes + "desktop/winui3", "Client", "Windows 终端"),
        new("docker", "Docker", "部署",
            "将 Web API 封装成可独立构建和运行的容器镜像。",
            "用 SDK 镜像发布应用，再将产物放进运行时镜像，映射端口并验证健康接口。",
            "ASP.NET Core Web API · Docker 发布", Notes + "deploy/webapi-docker", "Host", "容器主机"),
        new("iis", "IIS", "部署",
            "在现有 Windows 服务器上托管企业站点与接口。",
            "按发布包、站点绑定与目录权限逐项建站。先验证健康接口返回 JSON，再接入前端。",
            "IIS 建站与发布 ASP.NET Core 8 / 10 Web API", Notes + "deploy/iis", "Host", "Windows Server"),

        new("fastapi", "FastAPI", "API",
            "为 Python 业务逻辑提供带参数校验的 HTTP 接口。",
            "用 Pydantic 声明数据模型，以依赖注入管理数据库会话，通过测试客户端替换依赖。",
            "FastAPI · 路由、Pydantic、依赖、ORM、认证与测试", Notes + "runtime/fastapi", "Service", "应用服务器"),
        new("nginx", "Nginx", "部署",
            "为静态页面与后端接口设置统一的反向代理入口。",
            "示例对照保留与移除接口前缀的代理配置，并检查健康接口是否误返回网页。",
            "Nginx、局域网与健康检查", Notes + "deploy/proxy", "Host", "反向代理服务器"),
        new("tauri", "Tauri 2", "桌面端",
            "复用 Web 界面，交给 Rust 处理本地文件与导出。",
            "React 调用注册的 Rust 命令，后者校验参数并返回结果。文中还演示了 PDF 文件处理。",
            "Tauri 2 与 Rust 命令通信", Notes + "desktop/tauri", "Client", "本机"),
        new("winforms", "WinForms", "桌面端",
            "开发以窗体、对话框和自定义绘图为主的桌面工具。",
            "通过文件读写、图片轮播与 GDI+ 绘图示例，说明控件交互和跨线程更新。",
            "WinForms 控件、线程、GDI+ 与播放器", Notes + "desktop/winforms", "Client", "Windows 终端"),
        new("rtkquery", "RTK Query", "前端",
            "在 React 中管理接口缓存和编辑后的列表刷新。",
            "学生记录更新后使对应缓存标签失效，仍订阅该数据的列表或详情会重新请求。",
            "RTK Query 学生 CRUD 与缓存失效", Notes + "react/student-api", "Client", "浏览器"),
        new("signalr", "SignalR", "API",
            "把业务记录的变化及时推送给其他在线用户。",
            "数据库提交后由 Hub 广播变更记录的编号，浏览器据此刷新相应缓存。",
            "SignalR 推送与 Blazor 交互模式", Notes + "api/realtime", "Service", "应用服务器"),
        new("express", "Express 5", "API",
            "用 Node.js 承接业务路由、会话和前端页面请求。",
            "从路由拆分和参数处理讲到统一错误响应，并给出 React 开发代理与容器部署示例。",
            "Express 5 · HTTP 接口、React、登录与 Docker", Notes + "runtime/express", "Service", "应用服务器"),
        new("efcore", "EF Core", "后端",
            "在 .NET 应用中映射业务实体、维护关系和迁移。",
            "以一条笔记的多条修订配置关系和删除行为，说明上下文、迁移与变更跟踪。",
            "EF Core 10 模型与 Fluent API", Notes + "data/ef", "Service", "应用服务器"),
        new("mongodb", "MongoDB", "数据库",
            "按文档组织常一起读取的字段和有界子项。",
            "笔记示例将持续增长的历史拆到独立集合，并通过聚合和索引处理查询。",
            "MongoDB 容器、增删改查与聚合索引", Notes + "data/mongo", "Data", "数据库服务器"),
        new("sqlite", "SQLite", "数据库",
            "在本机文件中保存数据，或为接口测试隔离数据。",
            "FastAPI 测试在临时路径创建 test.db，用独立会话替换应用原有的数据库依赖。",
            "FastAPI · 路由、Pydantic、依赖、ORM、认证与测试", Notes + "runtime/fastapi#testclient-与依赖替换", "Data", "本机"),
        new("compose", "Docker Compose", "部署",
            "统一启动前端、接口与数据库，定义服务网络和数据卷。",
            "浏览器访问主机端口，前端容器通过服务名连接接口，接口在内部网络访问数据库。",
            "Docker Compose · React、API 与 SQL Server", Notes + "deploy/compose", "Host", "容器主机"),
        new("vite", "Vite", "前端",
            "创建前端工程、代理开发请求并构建静态发布文件。",
            "示例区分开发代理与生产访问路径，说明环境变量、模块别名和子目录发布。",
            "Vite 工程、环境变量与开发代理", Notes + "react/vite", "Client", "开发工作站"),
        new("swagger", "Swagger UI", "API",
            "将接口定义显示为可查看参数和发送请求的调试页。",
            "排查时分别访问 OpenAPI 文档、检查界面加载，再通过页面发起实际接口请求。",
            "Swagger 文档、XML 注释与调试", Notes + "api/swagger", "Service", "测试环境"),
        new("playwright", "Playwright", "开发工具",
            "在浏览器里自动操作页面，验证关键业务流程。",
            "从 C# 控制台项目启动 Chromium，使用定位器查找页面元素并执行异步断言。",
            "C# Playwright · 浏览器自动化", Notes + "testing/playwright", "Tool", "测试环境"),
        new("xunit", "xUnit", "开发工具",
            "通过测试宿主核对接口路由、状态码和响应内容。",
            "用 WebApplicationFactory 启动测试应用，同时检查媒体类型与正文，识别返回网页的误报。",
            "xUnit Fixture 与 WebApplicationFactory", Notes + "testing/factory", "Tool", "测试环境"),
        new("git", "Git", "开发工具",
            "组织多人协作的代码分支、合并记录与发布标签。",
            "笔记区分工作区与暂存区，说明远程同步、冲突处理和标签操作。",
            "Git · 工作区、分支、远程仓库与标签", Notes + "tools/git", "Tool", "开发工作站"),
        new("closedxml", "ClosedXML", "后端",
            "从桌面程序或接口导出保留编号和数值类型的报表。",
            "复核表把编号写为文本，数量保留数值类型。生成工作簿后再读回检查结果。",
            "C# 导出 Excel：ClosedXML 与 Open XML", Notes + "office/closedxml", "Service", "应用服务器"),
        new("ortools", "OR-Tools", "后端",
            "按人员资格、工时和设备占用约束安排生产任务。",
            "为候选人员建立可选区间，每单只选一人，再用不重叠约束避免重复占用。",
            "从全局就绪队列到 OR-Tools 排产练习", Notes + "planning/schedule", "Service", "应用服务器"),
        new("lightgbm", "LightGBM", "AI 与检索",
            "按历史工单与负荷特征做表格回归与残差修正。",
            "工时回归使用 ActualEngineeringHours 列与类别编码，结合残差上限和经验回退值控制异常偏差。",
            "ML.NET 与 LightGBM 工时残差修正", Notes + "planning/forecast", "Tool", "应用服务器"),
        new("onnx", "ONNX Runtime", "AI 与检索",
            "在本地 C# 应用加载模型执行实体识别与推理。",
            "固定模型版本、词表与标签映射，先读 InferenceSession 输入元数据，再在本地完成推理。",
            "C# 本地推理、ONNX Runtime 与实体识别", Notes + "ai/onnx", "Tool", "Windows 终端"),
        new("lucene", "Lucene.NET", "AI 与检索",
            "为桌面或单机数据提供本地全文检索与精确编号查找。",
            "区分精确编号与分词标题字段，先验证内存索引，再处理文档更新与重复导入去重。",
            "Lucene.NET 本地全文检索与索引更新", Notes + "ai/lucene", "Tool", "本机"),
        new("rag", "向量检索与 RAG", "AI 与检索",
            "按语义相似度召回文档片段并关联原文出处引用。",
            "用词表与 Embedding 计算稠密向量余弦相似度，在生成前检索可回溯原文的片段。",
            "向量检索与 RAG · 分词、召回与引用", Notes + "ai/retrieval", "Tool", "应用服务器"),
        new("router", "React Router v8", "前端",
            "在 React 19 中组织嵌套布局、参数路由与导航状态。",
            "React Router v8 已移除 react-router-dom，统一从 react-router 导入声明式与对象路由。",
            "声明式路由、嵌套布局与参数", Notes + "react/routes", "Client", "浏览器"),
        new("jwt", "JWT Bearer", "API",
            "用 Bearer 令牌实现前后端分离接口的身份认证与鉴权。",
            "对照 HS256 与 RS256 签名方式，规范 Claims 边界，通过 HTTPS 与 Authorization 请求头传递令牌。",
            "JWT 登录 · HS256、RS256 与 Bearer 验证", Notes + "auth/jwt", "Service", "应用服务器"),
        new("adonet", "ADO.NET", "后端",
            "用参数化 SQL、存储过程和批量写入高效访问数据库。",
            "使用 Microsoft.Data.SqlClient 与 SqlParameter 防注入，配合事务、SqlBulkCopy 和表值参数。",
            "ADO.NET · SqlConnection、SqlCommand 与数据读取", Notes + "data/ado", "Service", "应用服务器"),
        new("pdm", "SOLIDWORKS PDM", "桌面端",
            "集成工程图纸版本、配置参数与 Excel 批量核对流程。",
            "通过文件 ID 与受控版本定位图纸，将查找、权限检查、预览与写入拆开以防误覆盖。",
            "SOLIDWORKS PDM 文件、版本与配置表", Notes + "desktop/pdm", "Client", "Windows 终端")
    ]);

    // Catalog order is independent of the four curated home pages and the saved node order.
    private static readonly (string Zh, string En, string Aliases)[] Areas =
    [
        ("前端", "Frontend", "web ui front-end 浏览器 客户端"),
        ("API", "API", "接口 接口层 webapi http"),
        ("后端", "Backend", "服务端 业务逻辑 back-end"),
        ("数据库", "Database", "数据存储 storage db"),
        ("桌面端", "Desktop", "客户端 desktop client"),
        ("部署", "Deployment", "运维 hosting devops"),
        ("AI 与检索", "AI & Search", "人工智能 搜索 retrieval"),
        ("开发工具", "Dev tools", "测试 工具 testing"),
    ];

    private static readonly IReadOnlyList<ComponentInfo> English =
        Array.AsReadOnly(Chinese.Select(Translate).ToArray());

    private static readonly Dictionary<string, int> ById =
        Chinese.Select((c, i) => (c.Id, i)).ToDictionary(x => x.Id, x => x.i, StringComparer.Ordinal);

    public static IReadOnlyList<ComponentInfo> All => Loc.English ? English : Chinese;
    public static ComponentInfo Get(string id) => All[ById[id]];
    public static bool TryGet(string id, [NotNullWhen(true)] out ComponentInfo? item)
    {
        item = ById.TryGetValue(id, out var index) ? All[index] : null;
        return item != null;
    }

    public static IEnumerable<string> Categories => Areas.Select(a => Loc.Pick(a.Zh, a.En));
    public static int Order(string id) => ById.TryGetValue(id, out var index)
        ? Array.FindIndex(Areas, a => a.Zh == Chinese[index].Category) : Areas.Length;

    private static readonly string[] Terms = Chinese.Select((zh, i) =>
    {
        var en = English[i];
        return string.Join(" ", zh.Id, zh.Name, en.Name, zh.Category, en.Category, Areas[Order(zh.Id)].Aliases,
            zh.Direction, en.Direction, zh.Guidance, en.Guidance, zh.ArticleTitle);
    }).ToArray();

    public static IEnumerable<ComponentInfo> Search(string query, string? category = null)
    {
        var words = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return All.Where(c => (category == null || c.Category == category)
            && words.All(w => Terms[ById[c.Id]].Contains(w, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(c => Order(c.Id));
    }
}
