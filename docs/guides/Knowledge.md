# 技术组件与 Jerry 开发笔记

专业模式的 32 款组件对应 [Jerry 中文笔记目录](https://luxoep.github.io/zh-Hans/docs/intro) 中的 31 篇文章。FastAPI 和 SQLite 引用同篇笔记，SQLite 直接定位到文中使用临时数据库的测试示例。

## 如何理解组件卡片

- **原文依据**　文章标题、链接和笔记摘要来自已核对的中文正文。笔记中的示例环境不代表用户机器上的实际配置。
- **工作台建议**　适用方向、分类与建议部署位置由工作台根据使用场景整理。例如 EF Core 归在运行它的应用服务一侧，SQLite 适合放在本机。新组件的实际位置初始为「待分配」，需要操作者按项目设置。
- **项目决策**　右侧全局购物车支持操作者自定义任意方案分组（并 100% 兼容旧版方案 A/B 项目），各分组分别记录实际选择的组件、连线与部署位置。跨项目复用文章不要求沿用任何示例组合。
- **同步范围**　[目录快照](../../src/JerryWorkstation.Core/Knowledge/Knowledge.cs) 随客户端发布，浏览和搜索使用本地数据。打开原文或主动复验时需要联网。站点变更后须重新核对正文和适用范围，再更新目录并发布。

## 技术分类与双语检索

技术选型页和购物车按主要用途排列。前端负责浏览器界面，API 包括接口框架、推送、认证和调试，后端收录数据访问与业务处理库，数据库收录实际存储引擎。一个组件只列一次，分类不限制它在项目中的用法。搜索支持中文、英文及组件 ID。

| 中文 | English | 数量 |
| --- | --- | ---: |
| 前端 | Frontend | 4 |
| API | API | 6 |
| 后端 | Backend | 4 |
| 数据库 | Database | 3 |
| 桌面端 | Desktop | 4 |
| 部署 | Deployment | 4 |
| AI 与检索 | AI & Search | 4 |
| 开发工具 | Dev tools | 3 |

切换语言会切换应用内的适用方向和指引。原文标题、原文链接和在线复核内容保留中文。首页保留四组精选技术树，展示顺序与分类目录独立。

## 来源清单

| 技术 | 分类 | 适用方向 | 原文 |
| --- | --- | --- | --- |
| React | 前端 | 搭建带筛选、分页和编辑弹窗的业务管理页面。 | [React + Web API 完整联调 · 学生管理](https://luxoep.github.io/zh-Hans/docs/api/full-lab) |
| React Router v8 | 前端 | 在 React 19 中组织嵌套布局、参数路由与导航状态。 | [声明式路由、嵌套布局与参数](https://luxoep.github.io/zh-Hans/docs/react/routes) |
| RTK Query | 前端 | 在 React 中管理接口缓存和编辑后的列表刷新。 | [RTK Query 学生 CRUD 与缓存失效](https://luxoep.github.io/zh-Hans/docs/react/student-api) |
| Vite | 前端 | 创建前端工程、代理开发请求并构建静态发布文件。 | [Vite 工程、环境变量与开发代理](https://luxoep.github.io/zh-Hans/docs/react/vite) |
| ASP.NET Core | API | 用 C# 为客户端提供查询、录入和更新接口。 | [Web API · Controller 与 Swagger](https://luxoep.github.io/zh-Hans/docs/api/start) |
| FastAPI | API | 为 Python 业务逻辑提供带参数校验的 HTTP 接口。 | [FastAPI · 路由、Pydantic、依赖、ORM、认证与测试](https://luxoep.github.io/zh-Hans/docs/runtime/fastapi) |
| Express 5 | API | 用 Node.js 承接业务路由、会话和前端页面请求。 | [Express 5 · HTTP 接口、React、登录与 Docker](https://luxoep.github.io/zh-Hans/docs/runtime/express) |
| SignalR | API | 把业务记录的变化及时推送给其他在线用户。 | [SignalR 推送与 Blazor 交互模式](https://luxoep.github.io/zh-Hans/docs/api/realtime) |
| Swagger UI | API | 将接口定义显示为可查看参数和发送请求的调试页。 | [Swagger 文档、XML 注释与调试](https://luxoep.github.io/zh-Hans/docs/api/swagger) |
| JWT Bearer | API | 用 Bearer 令牌实现前后端分离接口的身份认证与鉴权。 | [JWT 登录 · HS256、RS256 与 Bearer 验证](https://luxoep.github.io/zh-Hans/docs/auth/jwt) |
| EF Core | 后端 | 在 .NET 应用中映射业务实体、维护关系和迁移。 | [EF Core 10 模型与 Fluent API](https://luxoep.github.io/zh-Hans/docs/data/ef) |
| ADO.NET | 后端 | 用参数化 SQL、存储过程和批量写入高效访问数据库。 | [ADO.NET · SqlConnection、SqlCommand 与数据读取](https://luxoep.github.io/zh-Hans/docs/data/ado) |
| ClosedXML | 后端 | 从桌面程序或接口导出保留编号和数值类型的报表。 | [C# 导出 Excel：ClosedXML 与 Open XML](https://luxoep.github.io/zh-Hans/docs/office/closedxml) |
| OR-Tools | 后端 | 按人员资格、工时和设备占用约束安排生产任务。 | [从全局就绪队列到 OR-Tools 排产练习](https://luxoep.github.io/zh-Hans/docs/planning/schedule) |
| SQL Server | 数据库 | 存放有外键关系、事务和并发更新要求的业务记录。 | [SQL Server · 表设计、索引与事务](https://luxoep.github.io/zh-Hans/docs/data/design) |
| SQLite | 数据库 | 在本机文件中保存数据，或为接口测试隔离数据。 | [FastAPI · 路由、Pydantic、依赖、ORM、认证与测试 · TestClient 小节](https://luxoep.github.io/zh-Hans/docs/runtime/fastapi#testclient-与依赖替换) |
| MongoDB | 数据库 | 按文档组织常一起读取的字段和有界子项。 | [MongoDB 容器、增删改查与聚合索引](https://luxoep.github.io/zh-Hans/docs/data/mongo) |
| WinUI 3 | 桌面端 | 构建需要多页面导航和状态保留的 Windows 工具。 | [WinUI 3 · 窗口与导航](https://luxoep.github.io/zh-Hans/docs/desktop/winui3) |
| WinForms | 桌面端 | 开发以窗体、对话框和自定义绘图为主的桌面工具。 | [WinForms 控件、线程、GDI+ 与播放器](https://luxoep.github.io/zh-Hans/docs/desktop/winforms) |
| Tauri 2 | 桌面端 | 复用 Web 界面，交给 Rust 处理本地文件与导出。 | [Tauri 2 与 Rust 命令通信](https://luxoep.github.io/zh-Hans/docs/desktop/tauri) |
| SOLIDWORKS PDM | 桌面端 | 集成工程图纸版本、配置参数与 Excel 批量核对流程。 | [SOLIDWORKS PDM 文件、版本与配置表](https://luxoep.github.io/zh-Hans/docs/desktop/pdm) |
| Nginx | 部署 | 为静态页面与后端接口设置统一的反向代理入口。 | [Nginx、局域网与健康检查](https://luxoep.github.io/zh-Hans/docs/deploy/proxy) |
| IIS | 部署 | 在现有 Windows 服务器上托管企业站点与接口。 | [IIS 建站与发布 ASP.NET Core 8 / 10 Web API](https://luxoep.github.io/zh-Hans/docs/deploy/iis) |
| Docker | 部署 | 将 Web API 封装成可独立构建和运行的容器镜像。 | [ASP.NET Core Web API · Docker 发布](https://luxoep.github.io/zh-Hans/docs/deploy/webapi-docker) |
| Docker Compose | 部署 | 统一启动前端、接口与数据库，定义服务网络和数据卷。 | [Docker Compose · React、API 与 SQL Server](https://luxoep.github.io/zh-Hans/docs/deploy/compose) |
| LightGBM | AI 与检索 | 按历史工单与负荷特征做表格回归与残差修正。 | [ML.NET 与 LightGBM 工时残差修正](https://luxoep.github.io/zh-Hans/docs/planning/forecast) |
| ONNX Runtime | AI 与检索 | 在本地 C# 应用加载模型执行实体识别与推理。 | [C# 本地推理、ONNX Runtime 与实体识别](https://luxoep.github.io/zh-Hans/docs/ai/onnx) |
| Lucene.NET | AI 与检索 | 为桌面或单机数据提供本地全文检索与精确编号查找。 | [Lucene.NET 本地全文检索与索引更新](https://luxoep.github.io/zh-Hans/docs/ai/lucene) |
| 向量检索与 RAG | AI 与检索 | 按语义相似度召回文档片段并关联原文出处引用。 | [向量检索与 RAG · 分词、召回与引用](https://luxoep.github.io/zh-Hans/docs/ai/retrieval) |
| Git | 开发工具 | 组织多人协作的代码分支、合并记录与发布标签。 | [Git · 工作区、分支、远程仓库与标签](https://luxoep.github.io/zh-Hans/docs/tools/git) |
| Playwright | 开发工具 | 在浏览器里自动操作页面，验证关键业务流程。 | [C# Playwright · 浏览器自动化](https://luxoep.github.io/zh-Hans/docs/testing/playwright) |
| xUnit | 开发工具 | 通过测试宿主核对接口路由、状态码和响应内容。 | [xUnit Fixture 与 WebApplicationFactory](https://luxoep.github.io/zh-Hans/docs/testing/factory) |

## 复验

在仓库根目录运行下面的命令。第一项仅验证本地条目，第二项再检查线上来源。

```powershell
dotnet run --project tests/JerryWorkstation.Knowledge.Tests -c Release
dotnet run --project tests/JerryWorkstation.Knowledge.Tests -c Release -- --live
```

2026-12-26 在 Windows 上复验通过。共 5 类、32 项，本地 ID、元数据与前六项排序检查通过。在线核对目录与 31 篇原文，32 个目标标题一致，64 处正文片段匹配。对 SQLite 的两处检查限定在指定小节内。

[复验程序](../../tests/JerryWorkstation.Knowledge.Tests/Program.cs) 要求页面直接返回 HTTP 200 和 HTML，逐条检查目录是否收录、文章主标题是否一致、正文是否含两处约定片段。链接跳转、标题变化、正文片段消失或网络失败均会以非零状态退出。片段检查用于发现内容变化，摘要与方向仍需逐篇人工核对。
