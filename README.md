<div align="center">

# BetterNetworkStatus

[![License: MITNC-1.0](https://img.shields.io/badge/License-MITNC--1.0-red.svg)](https://github.com/the-shop/mitnc/blob/main/LICENSE)

更小巧的 ClassIsland 网络状态显示组件，用三根信号格直观展示延迟与连通状态

![ClassIsland](https://img.shields.io/badge/ClassIsland-2.1.0.1-42B883)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)
![Platform](https://img.shields.io/badge/Platform-Windows%20x64-0078D6)
![GitHub stars](https://img.shields.io/github/stars/yelina123/BetterNetworkStatus)

</div>

---

## 效果预览

![预览](docs/preview.svg)

## 特性

- **紧凑信号格**：三根矩形信号条（宽 3px，总宽约 13px），底部对齐、高度递增，比纯文字组件更省空间
- **三档延迟分级**：优秀（3 格亮绿）/ 一般（2 格橙）/ 较差（1 格橙红）
- **两种检测模式**：TCP 测试（默认，建立连接耗时）与 Ping 测试（ICMP）
- **受限状态**：TCP 不通但 Ping 通时显示琥珀色信号条 + 「!」徽标，一眼区分「只通 ICMP」与真正断网
- **无网络图标**：三根空心描边信号条（不使用红叉），与正常态形成「实心 / 空心」对比
- **默认不显示数字**：默认仅信号条，不显示毫秒；在设置中切换后才显示「信号条 + 延迟数字」或「仅延迟数字」
- **可自定义**：延迟阈值、刷新间隔、检测目标、单色模式

## 状态说明

| 状态 | 图标 | 颜色 | 条件 |
|------|------|------|------|
| 优秀 | 3 格 | 亮绿 | 延迟 < 优秀阈值（默认 50ms） |
| 一般 | 2 格 | 橙色 | 优秀阈值 ≤ 延迟 ≤ 较差阈值（默认 300ms） |
| 较差 | 1 格 | 橙红 | 延迟 > 较差阈值 |
| 受限 | 3 / 2 / 1 格 + 「!」 | 琥珀 | TCP 不通，但 Ping 通 |
| 无网络 | 3 根空心条 | 灰色 | TCP 与 Ping 都不通 |

> 优秀与一般之间不再有单独的「良好」档：默认 < 50ms 优秀，50–300ms 一般，> 300ms 较差。
> 开启单色模式后，正常状态的信号条统一为白色，仅靠格数判断；受限状态仍保留琥珀色「!」提示。

### 检测逻辑

- **TCP 测试（默认）**：对检测目标的主机和端口建立 TCP 连接，以建连耗时作为延迟。端口取自检测目标：`https` 默认 443、`http` 默认 80，也可以直接写 `host:port`。
- **Ping 测试**：ICMP 回显，以往返时间作为延迟。
- 当前模式检测失败时，会自动用另一种方式补测一次：
  - TCP 不通、Ping 通 → 显示「受限」图标（琥珀色 + 「!」）；
  - Ping 不通、TCP 通 → 说明网络其实可用（只是 ICMP 被屏蔽），按 TCP 延迟正常显示；
  - 两者都不通 → 显示「无网络」空心图标。

> 旧版本的「自动 / HTTP」模式已移除，升级后自动迁移为 TCP 测试；旧版本 ICMP 模式迁移为 Ping 测试。

## 安装

1. 从 [Releases](https://github.com/yelina123/BetterNetworkStatus/releases) 下载发布包（或按下方指引自行构建）
2. **完全关闭 ClassIsland**
3. 将插件文件夹整个放入 ClassIsland 的插件目录：`<ClassIsland>/data/Plugins/BetterNetworkStatus`
4. 启动 ClassIsland，在插件页面确认状态正常
5. 在主界面编辑模式中添加「迷你网络延迟」组件

> 插件目录必须放置编译产物（dll / deps.json / manifest.yml 等），不要直接复制源代码。

## 设置项

| 设置项 | 默认值 | 说明 |
|--------|--------|------|
| 检测目标 | `https://www.baidu.com` | 域名或 IP，可带端口；TCP 模式使用其中的主机和端口 |
| 检测模式 | TCP 测试 | TCP 测试 / Ping 测试（ICMP） |
| 刷新间隔 | 2 秒 | 可调 1-60 秒 |
| 显示样式 | 仅信号条 | 仅信号条（默认，不显示毫秒）/ 信号条 + 延迟数字 / 仅延迟数字 |
| 单色模式 | 关闭 | 正常状态信号条统一白色，不随延迟变色 |
| 优秀阈值 | 50ms | 低于该值显示为优秀 |
| 较差阈值 | 300ms | 高于该值显示为较差，其余为一般 |

## 兼容性

| 项目 | 要求 |
|------|------|
| ClassIsland | 2.1.0.1 及以上（插件 API 2.2.0.0） |
| 运行时 | .NET 8.0（ClassIsland 内置） |
| 平台 | Windows x64 |

## 从源码构建

```bash
dotnet build -c Release
```

输出目录：`bin/Release/net8.0-windows/`，将其中全部文件复制到插件目录即可。

## 技术栈

ClassIsland.PluginSdk 2.0.0.1 · CommunityToolkit.Mvvm 8.2.1 · Avalonia 11.3

## 致谢

网络检测逻辑参考了 [SystemTools](https://github.com/Programmer-MrWang/SystemTools) 插件的 NetworkStatusComponent 实现。
