# 验证说明

验证日期：2026-12-23（Asia/Shanghai）。  
环境：Windows 10 x64、.NET Framework 4.8、官方启动器 1.2.8.2416、B 服启动器 1.2.8.2373。

## 初始对比

用目录中逐文件 SHA-256 对比官方已安装客户端（1.0.0.0 / hotfix 1.0.0.36）和 `byzcPCb_bilibili_20261202` 安装包内的基础客户端（1.0.0.0）：

| 分类 | 文件数 |
|---|---:|
| 两边完全相同 | 146 |
| 两边都有但内容不同 | 18 |
| 仅 B 服基础包存在 | 71 |

官服渠道覆盖清单：18 个不同文件 + 官服独有 `SilverPalace\Binaries\Win64\version.dll`，共 19 个（约 819.5 MiB）。

B服渠道覆盖清单：18 个不同文件 + 71 个 B 服独有文件，共 89 个（约 1005.0 MiB）。

完整逐文件清单在 `bili-vs-official-files.json`；两个渠道的 SHA-256 清单在 `manifests/`。

## 隔离副本实测

在安装在独立目录、使用独立 AppData 的 B 服基础包副本上测试：

1. **B服 → 官服**：写入 19 个官服渠道文件，移除 71 个 B 服独有文件；`compare` 结果 19/19 一致；`game.conf.dat` 的 `gamePackagePlatform` 为 `official`。
2. **官服 → B服**：写入 89 个 B 服渠道文件，移除 1 个官服独有文件 `version.dll`；`compare` 结果 89/89 一致；`gamePackagePlatform` 为 `bilibili`。
3. **一键回滚**：从 B 服切回官服，19/19 一致。
4. **界面端到端**：点击“切换到 B 服”→ 确认 → 界面显示“当前已是 B 服”；点击“回滚到官服”→ 确认 → 界面显示“当前已是官服”。
5. **B 服启动器**：切换后的 B 服启动器进程正常响应，主窗口标题为“白银之城”，未用真实账号登录、未点击“开始游戏”。

## 未验证与已知限制

- 未进行真实账号登录或进入游戏；登录与邮件验证码步骤由玩家本人完成。
- 未在自动化中完成 B 服首次启动后的在线更新或游戏内功能测试。
- 游戏以后更新可能改变文件布局；工具不是通用自动适配器。发布包默认使用 `F:\SilverPalaceGames\Silver Palace`、`D:\SilverPalaceLauncherCN`、`D:\SilverPalaceLauncherBilibili` 路径。
- 真实安装的原官服客户端未被切换；对比时保持 `official` 配置。
- 非官方工具，不修改反作弊、不绕过授权验证、不迁移游戏账号。

## 证据文件

- `bili-vs-official-files.json` — 第一次逐文件比对的状态、长度、路径。
- `manifests/official.json`、`manifests/bilibili.json` — 两个渠道快照清单及 SHA-256。
- `verification-ui-switch.log` — 界面切换/回滚测试输出（不含账号信息）。
- `verification-ui-audit.txt` — 界面文字和边界审计。
- `ui-preview.png` — 工具界面预览。

> 这些证据只反映构建时的版本；请勿用它们推断未来版本仍完全相同。
