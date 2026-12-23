# 白银之城 · 官服 ⇄ B服 渠道转换器

一个面向《白银之城》PC 版的 Windows 图形工具：在已安装的官服客户端和 B 服客户端之间切换渠道文件，并自动备份、校验和回滚。

![界面预览](docs/ui-preview.png)

> **非官方社区工具**，不代表乐元素、哔哩哔哩或 GitHub。  
> **官 B 同服 ≠ 账号互通。** 两边使用各自的登录账号。本工具只切换客户端渠道文件，不迁移账号、不修改存档、不绕过登录，也不收集账号凭据。

## 下载

**推荐直接从 GitHub Releases 下载完整运行包：**

👉 [打开最新 Release](https://github.com/silver-detective-2026/silver-palace-channel-switcher/releases/latest)

- 由于 GitHub Release 单文件上限为 2 GiB，完整包拆成了 `SilverSwitch-Windows-v1.0.0.7z.001`、`.002` 等分卷。**把所有分卷下载到同一文件夹**，再用 [7-Zip](https://www.7-zip.org/) 打开 `.7z.001` 解压。
- 释放出 `SilverSwitch\SilverSwitch.exe`。首次运行前请完全退出《白银之城》游戏、官服启动器和 B 服启动器。
- 本仓库不提交大型二进制文件；运行所需的数据文件只随 Release 附件分发。
- 若 Windows 提示“未知发布者”，这是未购买代码签名的本地工具。请核对 Release 中的 SHA-256，确认来源后再决定是否以管理员身份运行。

详细步骤、常见问题和回滚方法见 **[完整图文教程](docs/TUTORIAL.md)**。

## 快速开始

1. 退出游戏与所有启动器，解压 Release 分卷。
2. 双击 `SilverSwitch.exe`，在 Windows UAC 提示中选择允许。
3. 界面会自动检测游戏目录与当前渠道（`官服` 或 `B服`）。
4. 点击“切换到 B 服”或“切换到官服”，阅读确认提示并等待完成。
5. 切换后使用界面里的“启动官服/B服登录器”；首次切到 B 服会自动部署随工具附带的 B 服登录器。
6. 后续想恢复，点“回滚到官服/B服”。

> 切换之后不要直接点另一渠道的快捷方式。启动器可能按自己渠道校验并覆盖文件。官服桌面快捷方式在切回官服后可正常使用。

## 功能

- **官服 ⇄ B服 文件切换**：替换渠道覆盖文件，移除旧渠道独有文件；公共资源与个人存档保留。
- **自动快照**：切换前把当前渠道的覆盖文件保存到 `data\channels\<渠道>\files` 并更新 `manifest.json`。
- **SHA-256 校验**：目标快照校验证书，`game.conf.dat` 用整文件复制保留启动器需要的校验行。
- **失败自动回滚**：复制/校验失败时用刚保存的原渠道快照自动恢复。
- **一键回滚**：读取 `data\state\last_switch.json` 并切回上次切换前渠道。
- **核对当前渠道**：将当前渠道文件与对应快照比对；启动器更新后的差异会如实提示。
- **首次自动部署 B 服登录器**：若目标 B 服启动器目录尚不存在，从 `data\bilibili-launcher` 解压到 `D:\SilverPalaceLauncherBilibili`。

## 实测结果

构建和验证环境：Windows 10 x64、.NET Framework 4.8、2026-12-23 的官方及 B 站中文渠道包。

- 官服渠道快照：19 个文件，约 819.5 MiB（18 个与 B 服基础包不同 + 官服独有 `version.dll`）。
- B服渠道快照：89 个文件，约 1005.0 MiB（18 个不同 + 71 个 B 服独有文件）。
- 隔离副本测试：B服 → 官服写入 19 个、移除 71 个，19/19 匹配。
- 官服 → B服写入 89 个、移除 1 个，89/89 匹配；一键回滚后 19/19 匹配。
- 界面端到端测试：点击切换、确认、回滚均通过；B 服启动器主窗口正常出现。
- **未验证**：真实账号登录、进入游戏、B 服首次在线更新、游戏后续版本的布局变化。

完整记录与对照清单见 [docs/VERIFICATION.md](docs/VERIFICATION.md)。

## 适用环境

发布包里的 `data\settings.json` 使用以下默认路径（可以在解压后修改）：

```json
{
  "GameDir": "F:\\SilverPalaceGames\\Silver Palace",
  "OfficialLauncherDir": "D:\\SilverPalaceLauncherCN",
  "BiliLauncherDir": "D:\\SilverPalaceLauncherBilibili"
}
```

- 官服：游戏 1.0.0.0 / hotfix 1.0.0.36，官方启动器 1.2.8.2416。
- B服：官方 B 站 PC 安装包 `byzcPCb_bilibili_20261202`，B 服启动器 1.2.8.2373，基础包 1.0.0.0。
- `game.conf.dat` 中 `gamePackagePlatform` 为 `official` 或 `bilibili`。
- 若你的游戏安装在别处，请同时修改 `data\settings.json` 和官服启动器保存的游戏路径；仅改工具路径而让启动器仍指向旧目录会造成路径不一致。本发布包不是任意版本通用的自动适配器。

## 工作原理与安全范围

以官方渠道包和本机官服安装做逐文件 SHA-256 对比，将文件分为“公共文件”和“渠道覆盖文件”。切换时只处理后者的清单：

1. 找到当前渠道并校验目标快照的每个文件；
2. 将当前渠道覆盖文件捕获到临时目录，再替换快照目录；
3. 把目标快照文件写到 `*.silverswitch.tmp`，哈希通过后替换目标；
4. 删除旧渠道覆盖清单中、目标渠道没有的文件；
5. 最后写入 `game.conf.dat` 并检查当前渠道；
6. 写 `last_switch.json`、清除 `pending.json`。

约 42 GB 的公共游戏资源、存档、设置和日志不在覆盖清单中。工具不会读取或传输登录令牌。`pending.json` 存在表示上次切换被中断，请先备份 `data\channels`，再重试切换或回滚。

## 仓库内容

- `src\` — C# 源码（Core / CLI / WinForms UI）。
- `docs\TUTORIAL.md` — 下载、安装、切换、回滚和 FAQ。
- `docs\ui-preview.png` — 界面预览。
- `docs\manifests\` — 两个渠道的文件清单及 SHA-256。
- `docs\bili-vs-official-files.json` — 初始逐文件对比证据。
- `build\` — 编译清单与运行时配置。
- `data\`、`downloads\` — 不提交到 Git；运行数据随 Release 分发。

## 从源码构建

源码使用 .NET Framework 4.8 自带的 C# 5 编译器（不需要额外 NuGet 包）：

```powershell
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /target:library /out:SilverSwitch.Core.dll /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll src\Core\*.cs
& $csc /target:exe /platform:x64 /out:SilverSwitch.Cli.exe /r:SilverSwitch.Core.dll /r:System.Web.Extensions.dll /win32manifest:build\cli.manifest src\Cli\*.cs
& $csc /target:winexe /platform:x64 /out:SilverSwitch.exe /r:SilverSwitch.Core.dll /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /win32icon:app.ico /win32manifest:build\ui.manifest src\UI\*.cs
```

运行还需要 Release 包里的 `data\channels`、`data\bilibili-launcher` 和 `data\settings.json`。构建后把 `build\runtime.config` 分别复制为两个 exe 的 `.config`。

## 来源与版权

- [《白银之城》官网](https://www.silverpalace.cn/zh-cn/entrance)
- [B站游戏中心《白银之城（PC版）》](https://www.biligame.com/detail/?id=118197)
- B站详情 API 的 `notice_title` 为“B服与官服互通”，`same_server_tag` 为“官B同服”。
- 渠道文件来自用户本机已安装的官服客户端与官方 B 站安装包；应用没有修改反作弊、不绕过授权验证。

原创源代码与文档采用 [MIT License](LICENSE)。游戏名称、游戏文件、启动器、商标及其衍生内容归乐元素、哔哩哔哩等原权利人所有，**不包含在 MIT 许可内**。详见 [NOTICE.md](NOTICE.md)。

## 免责声明

本项目为社区工具，按现状提供，不作任何明示或暗示担保。第三方工具可能违反游戏服务条款，使用前请自行评估；因游戏更新、启动器覆盖文件、账号或设备限制造成的损失，由使用者自行承担。请始终使用正版游戏与官方账号。
