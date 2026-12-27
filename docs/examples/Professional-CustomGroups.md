# 仓储与工程设计平台选型 · 技术选型方案

Jerry Workstation · Professional · 2026-12-26

## 项目需求

预计 120 人使用，仅内网访问。

- [x] 已有 Windows Server
- [ ] 手机访问
- [x] 离线操作
- [ ] 实时更新

> 多端桌面工程工具 + Web 轻量协作，按分组对比本地客户端与单机轻量化部署成本。

## 方案对比（桌面主力方案 / 轻量化备选）

- 共用组件　ASP.NET Core
- 仅 桌面主力方案　WinUI 3、SQL Server、Docker
- 仅 轻量化备选　React、SQLite、Nginx
- 部署位置不同　ASP.NET Core
- 共用的连线　无
- 仅 桌面主力方案 的连线　WinUI 3 → ASP.NET Core（HTTPS / JSON）、ASP.NET Core → SQL Server（EF Core 参数化）、Docker → ASP.NET Core（容器宿主）
- 仅 轻量化备选 的连线　React → Nginx（HTTPS）、Nginx → ASP.NET Core（反向代理）、ASP.NET Core → SQLite（本地持久化）

适用方向和知识指引根据各行引用的 Jerry 开发笔记整理。购物车、连线和部署位置来自项目配置，核对项由工作台根据项目条件生成。

## 桌面主力方案

| 组件 | 适用方向 | 知识指引 | 原文出处 | 部署位置 |
| --- | --- | --- | --- | --- |
| WinUI 3 | 构建需要多页面导航和状态保留的 Windows 工具。 | 菜单选择交给 NavigationView，页面切换交给 Frame。跨重启的数据需单独保存。 | [WinUI 3 · 窗口与导航](https://luxoep.github.io/zh-Hans/docs/desktop/winui3) | Windows 客户端 |
| ASP.NET Core | 用 C\# 为客户端提供查询、录入和更新接口。 | 从控制器模板创建项目，在 Program.cs 中注册服务和路由，再用 Swagger 调试请求。 | [Web API · Controller 与 Swagger](https://luxoep.github.io/zh-Hans/docs/api/start) | 应用服务器 |
| SQL Server | 存放有外键关系、事务和并发更新要求的业务记录。 | 以笔记与修订记录示范外键约束、版本检查和索引设计，并比较查询的逻辑读取量。 | [SQL Server · 表设计、索引与事务](https://luxoep.github.io/zh-Hans/docs/data/design) | 数据库节点 |
| Docker | 将 Web API 封装成可独立构建和运行的容器镜像。 | 用 SDK 镜像发布应用，再将产物放进运行时镜像，映射端口并验证健康接口。 | [ASP.NET Core Web API · Docker 发布](https://luxoep.github.io/zh-Hans/docs/deploy/webapi-docker) | 应用服务器 |

### 架构连线

```mermaid
flowchart LR
    n0["WinUI 3"]
    n1["ASP.NET Core"]
    n2["SQL Server"]
    n3["Docker"]
    n0 -->|"HTTPS #47; JSON"| n1
    n1 -->|"EF Core 参数化"| n2
    n3 -->|"容器宿主"| n1
```

### 部署拓扑

```mermaid
flowchart LR
    subgraph g0["Windows 客户端"]
        n0["WinUI 3"]
    end
    subgraph g1["应用服务器"]
        n1["ASP.NET Core"]
        n3["Docker"]
    end
    subgraph g2["数据库节点"]
        n2["SQL Server"]
    end
    n0 -->|"HTTPS #47; JSON"| n1
    n1 -->|"EF Core 参数化"| n2
    n3 -->|"容器宿主"| n1
```

### 工作台核对项

- [ ] 已要求离线操作，请确认暂存、同步和冲突处理。

## 轻量化备选

| 组件 | 适用方向 | 知识指引 | 原文出处 | 部署位置 |
| --- | --- | --- | --- | --- |
| React | 搭建带筛选、分页和编辑弹窗的业务管理页面。 | 学生管理示例对照数组与分页响应，说明如何让列表读取与接口格式一致。 | [React + Web API 完整联调 · 学生管理](https://luxoep.github.io/zh-Hans/docs/api/full-lab) | 浏览器端 |
| ASP.NET Core | 用 C\# 为客户端提供查询、录入和更新接口。 | 从控制器模板创建项目，在 Program.cs 中注册服务和路由，再用 Swagger 调试请求。 | [Web API · Controller 与 Swagger](https://luxoep.github.io/zh-Hans/docs/api/start) | 单机服务节点 |
| SQLite | 在本机文件中保存数据，或为接口测试隔离数据。 | FastAPI 测试在临时路径创建 test.db，用独立会话替换应用原有的数据库依赖。 | [FastAPI · 路由、Pydantic、依赖、ORM、认证与测试](https://luxoep.github.io/zh-Hans/docs/runtime/fastapi#testclient-与依赖替换) | 单机服务节点 |
| Nginx | 为静态页面与后端接口设置统一的反向代理入口。 | 示例对照保留与移除接口前缀的代理配置，并检查健康接口是否误返回网页。 | [Nginx、局域网与健康检查](https://luxoep.github.io/zh-Hans/docs/deploy/proxy) | 单机服务节点 |

### 架构连线

```mermaid
flowchart LR
    n0["React"]
    n1["ASP.NET Core"]
    n2["SQLite"]
    n3["Nginx"]
    n0 -->|"HTTPS"| n3
    n3 -->|"反向代理"| n1
    n1 -->|"本地持久化"| n2
```

### 部署拓扑

```mermaid
flowchart LR
    subgraph g0["浏览器端"]
        n0["React"]
    end
    subgraph g1["单机服务节点"]
        n1["ASP.NET Core"]
        n2["SQLite"]
        n3["Nginx"]
    end
    n0 -->|"HTTPS"| n3
    n3 -->|"反向代理"| n1
    n1 -->|"本地持久化"| n2
```

### 工作台核对项

- [ ] 已要求离线操作，请确认暂存、同步和冲突处理。
