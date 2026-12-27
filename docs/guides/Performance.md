# Performance · Professional 2.5.2

On the Windows 11 x64 test PC, the Release build ran at 1464 × 931 DIPs and 100% scaling with acrylic and motion enabled. The [navigation probe](../../tools/Test-Rendering.ps1) changes tabs 30 times at 320 ms intervals using an isolated workspace. It checks that all 30 outgoing animations reach their completion callbacks. The probe records UI callback intervals, not display FPS.

| Build and conditions | Completed exits | P95 interval | Longest interval |
| --- | ---: | ---: | ---: |
| 2.5.2 during window inspection, first run | 15/30 | 213.70 ms | 398.37 ms |
| 2.5.2 during window inspection, second run | 17/30 | 210.08 ms | 387.12 ms |
| 2.5.1 comparison during inspection | 18/30 | 192.70 ms | 367.39 ms |
| 2.5.2 after closing the inspection session | 30/30 | 18.23 ms | 74.87 ms |
| 2.5.2 repeat after closing the session | 30/30 | 18.67 ms | 73.45 ms |

The final [rendering sample](../measurements/rendering-v2.5.2.json) recorded 713 callbacks with a 13.34 ms median and four intervals over 33.34 ms. The [hardware sample](../measurements/hardware-v2.5.2.json) recorded 6.76% normalized process CPU and 2.80% average utilization for the busiest process 3D engine over about six seconds. The observations do not isolate a single cause of the slowdown. Test with and without active window inspection when investigating stalls.

Run [Test-Window.ps1](../../tools/Test-Window.ps1) separately on an unlocked Windows desktop for the Debug window checks. The script uses a new workspace under `artifacts/ui` and tests single-instance behavior, draft timing, five pages, a 12-group presentation and the reduced-effects fallback. The signed release excludes the Debug fixture.

## 第九阶段 · v2.5.2

本机 100% 缩放、毛玻璃和动画均开启，保持每次切换间隔 320 ms 的验收条件。窗口检查会话仍在运行时，新旧两版均有退场动画未完成。结束检查会话后，新版连续两次完成 30 次切页及 30 次退场，P95 分别为 18.23 和 18.67 ms。最后一轮 CPU 占用 6.76%，最忙的进程 GPU 3D 引擎平均占用 2.80%。以上数据仅反映本次切页场景，不能推算实际屏幕帧率或大型画布拖动性能。

## Professional 2.5.0

The Windows 11 x64 release was measured at 1464 × 931 DIPs and 100% scaling. The probe ran the same navigation code as a tab press, with the local acrylic brush, moving selection indicator, page transitions and global cart enabled. It recorded **30 animated changes and 30 completed exits**. The hardware probe waited for a ready signal from the running app.

| Measurement | Observed |
| --- | ---: |
| Rendering callbacks in 10.017 s | 716 |
| Median / P95 interval | 13.34 / 18.47 ms |
| Longest interval | 71.56 ms |
| Intervals above 33.34 ms | 4 |
| Process CPU, normalized to the machine | 6.62% |
| Busiest process 3D engine, average | 2.80% |

[Rendering sample](../measurements/rendering-v2.5.json) · [CPU and GPU sample](../measurements/hardware-v2.5.json) · [Reproduction script](../../tools/Test-Rendering.ps1)

These callbacks measure UI pacing. They do not measure physical display FPS, input latency or every possible interaction. This workload includes page construction. It does not simulate opening a large project or dragging multiple nodes. An earlier 2.5 trial reached a 248.53 ms maximum and lacked valid GPU counters. The final build creates offscreen catalog rows in batches. Each trial is a single observation.

## 第七阶段 · v2.5.0

实机打开独立毛玻璃和动画，全局购物车同步刷新。使用正常页面切换路径，30 次进入、30 次退出均完成。历史版本的探针使用即时切页后单独播放入场的方式，不覆盖完整的导航滑块和页面退场动画。两组数据的测试条件不同。

## Professional 渲染与资源占用历史记录

2026-12-26 在当前工作站运行 Windows x64 自包含 Release 客户端。操作系统构建号为 26300，处理器为 AMD Ryzen 5 3500X，6 个逻辑处理器，显卡为 NVIDIA GeForce GTX 1050 Ti。系统报告 1920 × 1080、74 Hz。系统缩放 100%，亚克力材质与过渡动画均开启。

## 第二至第六阶段 · 切页复用、卡顿修复与全应用缓冲动效（v2.0 → v2.4.0）

在项目根目录用 PowerShell 7 执行 `pwsh -NoProfile -File .\tools\Test-Rendering.ps1`。脚本预热 GPU 计数器后以全新本地目录打开 `--benchmark` 客户端（客户区 1464 × 931），每隔至少 320 毫秒更新方案并轮流切换各工作区页面，共 30 次（`v2.3.0+` 在右侧常驻实时刷新全局购物车的同时轮换 5 个工作区）。

- **`v2.0.0` 优化**：全局缓存画刷与单实例 `DesktopAcrylicBackdrop`，页面保留常驻骨架与按 ID 池化控件，画布增量复用节点与连线。
- **`v2.3.0` 卡顿与渲染根因修复**：消除跨隐藏页面共享的静态 `AcrylicBrush` 单例生命周期竞态；将系统托盘 RPC 迁至后台串行队列并移除 1.8 秒 UI 定时 RPC；重构 `HomePage` 一次性建树原地复用 8 槽位。
- **`v2.4.0` 导航悬浮精修与全应用 Apple 缓冲动效体系**：为 5 项悬浮导航构建极简无灰框 `DockTab` 模板并新增独立 Composition `HoverIndicator` 跟手悬停胶囊；全局购物车升级为 `Width` 缓动 + 裁剪同步淡入滑移开合；五页升级为定向交叉淡入滑出；首页技能树新增严格同心的跟随光环 `_cursorRing` 及节点/光晕/分支/预览卡/切组波浪缓冲；演示模式进出翻页、分组切换、卡片与弹窗全链路接入 Composition 缓冲过渡。

原始对照样本见 [优化前基线](../measurements/baseline-v2.json)、[v2.0.0 渲染记录](../measurements/rendering-v2.json)、[v2.2.0 渲染记录](../measurements/rendering-v2.2.json)、[v2.3.0 渲染记录](../measurements/rendering-v2.3.json)、[v2.4.0 渲染记录](../measurements/rendering-v2.4.json) 及 [v2.4.0 进程记录](../measurements/hardware-v2.4.json)。

| 指标 | 优化前基线（v2.0） | 第四阶段（v2.2.0） | 第五阶段（v2.3.0） | 第六阶段缓冲动效版（v2.4.0） |
| --- | ---: | ---: | ---: | ---: |
| 30 次跨页切换总用时 | 10.366 秒 | 9.954 秒 | 9.994 秒 | 10.001 秒 |
| WinUI Rendering 回调数 | 500 | 723 | 712 | 712 |
| 回调间隔中位数 | 13.33 ms | 13.33 ms | 13.34 ms | **13.34 ms** |
| 回调间隔 P95 | 57.43 ms | 13.64 ms | 17.15 ms | 18.15 ms |
| 最长回调间隔（含首次建页） | 205.04 ms | 148.21 ms | 118.38 ms | **116.53 ms** |
| 超过 33.34 ms 的间隔 | 83 | 6 | 5 | **5** |
| 进程平均 CPU 占整机容量 | — | 8.02% | 5.73% | **6.68%** |
| 最忙单个进程 3D 引擎平均利用率 | — | 缺测 | 1.39% | **1.76%** |

注：v2.4.0 原始记录的最长回调间隔为 116.53 ms，超过 33.34 ms 的间隔有 5 次。历史探针未记录这些间隔对应的具体页面，未覆盖正常切页的完整过渡。

## 第一阶段历史基线（v1）

客户区 1424 × 895，每隔至少 320 毫秒切换一次技术层与需求条件，共 30 次。样本见 [渲染记录](../measurements/rendering.json) 和 [进程记录](../measurements/hardware.json)。

| 指标 | 复用候选控件前 | 交付版本 |
| --- | ---: | ---: |
| 切换场景用时 | 9.878 秒 | 9.823 秒 |
| WinUI Rendering 回调数 | 727 | 736 |
| 回调间隔中位数 | 13.34 ms | 13.33 ms |
| 回调间隔 P95 | 16.81 ms | 13.84 ms |
| 最长回调间隔 | 28.80 ms | 16.96 ms |
| 超过 33.34 ms 的间隔 | 0 | 0 |
| 进程平均 CPU 占整机容量 | 3.98% | 3.17% |
| 最忙的单个进程 3D 引擎平均利用率 | 1.48% | 1.57% |

## 测量方法与说明

以上均为当前工作站的单次或同负载对照观测值，后台进程可能影响测量，不作为跨设备帧率承诺。

- **界面线程**使用 WinUI 的 `CompositionTarget.Rendering` 回调间隔衡量画面更新节奏。该探针仅在 `--benchmark` 诊断模式中启用，不直接等同于显示器实际帧率、GPU 单帧耗时或输入延迟。
- **CPU** 在约 6 秒的独立采样窗口内记录进程总 CPU 时间增量，除以墙钟时间和逻辑处理器数。
- **GPU** 对相同进程的 3D 引擎计数器分别取差值，选利用率最高的一项，不叠加并行引擎，不包含独立桌面窗口管理器进程。计数缺失时脚本会报告缺测。
- **正常运行**使用 Windows Composition 执行位移、透明度与首页星光/悬浮缩放动画（关闭动效或失焦时自动停止）。全局复用画刷、图标与亚克力材质，规则在内存中计算，SQLite 和 Markdown 同步文件操作移至线程池。

## 手动回归

在应用设置中关闭玻璃与动效，确认五页、常驻全局购物车与悬浮导航回退到明亮实色面板、星光保持静态可见、文字对比度清晰。调整窗口至 1020 × 680 像素，确认五页切换、全局购物车与树形预览无文字裁切；连续快速点击首页切组 40 次（2.36 秒）与快速往返点击 5 项悬浮导航（1.34 秒）均零卡死、无残影。打开既有项目后确认未保存标志保持关闭。测试结束后退出隔离实例。
