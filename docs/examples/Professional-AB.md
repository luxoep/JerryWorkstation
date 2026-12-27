# 仓库收货与库存复核 · 技术选型方案

Jerry Workstation · Professional · 2026-12-26

## 项目需求

预计 60 人使用，仅内网访问。

- [x] 已有 Windows Server
- [ ] 手机访问
- [ ] 离线操作
- [ ] 实时更新

> 库管员在收货区扫码登记，复核员核对异常数量。两种方案均使用既有库存库，要求现场联网。
> 方案 A 沿用浏览器与现有 IIS 站点，试点时验证扫码输入和焦点切换。
> 方案 B 使用 Windows 专用客户端，接口独立部署。试点时验证扫码设备兼容性和终端升级流程。

## A / B 对比

- 共用组件　ASP.NET Core、SQL Server
- 仅 A　React、IIS
- 仅 B　WinUI 3、Nginx
- 部署位置不同　ASP.NET Core
- 共用的连线　ASP.NET Core → SQL Server
- 仅方案 A 的连线　React → IIS、IIS → ASP.NET Core
- 仅方案 B 的连线　WinUI 3 → Nginx、Nginx → ASP.NET Core

适用方向和知识指引根据各行引用的 Jerry 开发笔记整理。购物车、连线和部署位置来自项目配置，核对项由工作台根据项目条件生成。

## 方案 A

| 组件 | 适用方向 | 知识指引 | 原文出处 | 部署位置 |
| --- | --- | --- | --- | --- |
| React | 搭建带筛选、分页和编辑弹窗的业务管理页面。 | 学生管理示例对照数组与分页响应，说明如何让列表读取与接口格式一致。 | [React + Web API 完整联调 · 学生管理](https://luxoep.github.io/zh-Hans/docs/api/full-lab) | 库房浏览器 |
| IIS | 在现有 Windows 服务器上托管企业站点与接口。 | 按发布包、站点绑定与目录权限逐项建站。先验证健康接口返回 JSON，再接入前端。 | [IIS 建站与发布 ASP.NET Core 8 / 10 Web API](https://luxoep.github.io/zh-Hans/docs/deploy/iis) | 内网站点 01 |
| ASP.NET Core | 用 C\# 为客户端提供查询、录入和更新接口。 | 从控制器模板创建项目，在 Program.cs 中注册服务和路由，再用 Swagger 调试请求。 | [Web API · Controller 与 Swagger](https://luxoep.github.io/zh-Hans/docs/api/start) | 内网站点 01 |
| SQL Server | 存放有外键关系、事务和并发更新要求的业务记录。 | 以笔记与修订记录示范外键约束、版本检查和索引设计，并比较查询的逻辑读取量。 | [SQL Server · 表设计、索引与事务](https://luxoep.github.io/zh-Hans/docs/data/design) | 数据中心 02 |

### 架构连线

```mermaid
flowchart LR
    n0["React"]
    n1["IIS"]
    n2["ASP.NET Core"]
    n3["SQL Server"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

### 部署拓扑

```mermaid
flowchart LR
    subgraph g0["库房浏览器"]
        n0["React"]
    end
    subgraph g1["内网站点 01"]
        n1["IIS"]
        n2["ASP.NET Core"]
    end
    subgraph g2["数据中心 02"]
        n3["SQL Server"]
    end
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

### 工作台核对项

没有触发当前规则。上线前仍需验证环境和兼容性。

## 方案 B

| 组件 | 适用方向 | 知识指引 | 原文出处 | 部署位置 |
| --- | --- | --- | --- | --- |
| WinUI 3 | 构建需要多页面导航和状态保留的 Windows 工具。 | 菜单选择交给 NavigationView，页面切换交给 Frame。跨重启的数据需单独保存。 | [WinUI 3 · 窗口与导航](https://luxoep.github.io/zh-Hans/docs/desktop/winui3) | 仓库扫码工作站 |
| Nginx | 为静态页面与后端接口设置统一的反向代理入口。 | 示例对照保留与移除接口前缀的代理配置，并检查健康接口是否误返回网页。 | [Nginx、局域网与健康检查](https://luxoep.github.io/zh-Hans/docs/deploy/proxy) | 内网代理 03 |
| ASP.NET Core | 用 C\# 为客户端提供查询、录入和更新接口。 | 从控制器模板创建项目，在 Program.cs 中注册服务和路由，再用 Swagger 调试请求。 | [Web API · Controller 与 Swagger](https://luxoep.github.io/zh-Hans/docs/api/start) | 应用服务器 04 |
| SQL Server | 存放有外键关系、事务和并发更新要求的业务记录。 | 以笔记与修订记录示范外键约束、版本检查和索引设计，并比较查询的逻辑读取量。 | [SQL Server · 表设计、索引与事务](https://luxoep.github.io/zh-Hans/docs/data/design) | 数据中心 02 |

### 架构连线

```mermaid
flowchart LR
    n0["WinUI 3"]
    n1["Nginx"]
    n2["ASP.NET Core"]
    n3["SQL Server"]
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

### 部署拓扑

```mermaid
flowchart LR
    subgraph g0["仓库扫码工作站"]
        n0["WinUI 3"]
    end
    subgraph g1["内网代理 03"]
        n1["Nginx"]
    end
    subgraph g2["应用服务器 04"]
        n2["ASP.NET Core"]
    end
    subgraph g3["数据中心 02"]
        n3["SQL Server"]
    end
    n0 --> n1
    n1 --> n2
    n2 --> n3
```

### 工作台核对项

没有触发当前规则。上线前仍需验证环境和兼容性。
