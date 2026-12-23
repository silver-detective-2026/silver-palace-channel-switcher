# 《白银之城》官服 ⇄ B服 渠道转换器 · 使用教程

本教程对应 Release `v1.0.0`。这是一款**非官方**的本地文件切换工具；它不会迁移账号，也不会帮你绕过验证码或登录。

> **先记住：官 B 同服，不等于账号互通。** 官服与 B 服各用各的账号，存档是否可见以游戏服务器规则为准。切换前请先退出游戏和所有启动器。

## 1. 电脑要求

- Windows 10 / 11 x64，已安装 .NET Framework 4.8（Windows 10/11 通常自带）。
- 已安装《白银之城》PC 版。当前发布包验证的版本：
  - 官服：启动器 1.2.8.2416，基础包 1.0.0.0 / hotfix 1.0.0.36；
  - B服：B 站 PC 安装包 `byzcPCb_bilibili_20261202`，启动器 1.2.8.2373，基础包 1.0.0.0。
- 建议准备 8 GB 以上剩余空间，并确保能使用管理员权限。切换发生在游戏目录内，首次切到 B 服还会将启动器部署到 `D:\SilverPalaceLauncherBilibili`。

发布包默认路径：

| 用途 | 默认路径 |
|---|---|
| 游戏目录 | `F:\SilverPalaceGames\Silver Palace` |
| 官服启动器 | `D:\SilverPalaceLauncherCN\Launcher.exe` |
| B服启动器（自动部署） | `D:\SilverPalaceLauncherBilibili\Launcher.exe` |
| 工具位置（解压后） | `SilverSwitch\SilverSwitch.exe` |

如果你的游戏或启动器装在别处，见文末“路径不同怎么办”。

## 2. 下载与解压

1. 打开仓库的 [Releases 页面](https://github.com/silver-detective-2026/silver-palace-channel-switcher/releases/latest)。
2. 找到 `v1.0.0`，下载除源码包以外的**全部运行包分卷**，文件名类似：
   - `SilverSwitch-Windows-v1.0.0.7z.001`
   - `SilverSwitch-Windows-v1.0.0.7z.002`
   - ……
   分卷数量以 Release 页面显示为准，缺一卷都无法解压。
3. 可选：下载 Release 里的 `SHA256SUMS.txt`，验证分卷完整性。PowerShell 中在下载目录执行：

   ```powershell
   Get-FileHash .\SilverSwitch-Windows-v1.0.0.7z.* -Algorithm SHA256
   ```

   将结果与 `SHA256SUMS.txt` 对应行比较，必须完全一致。
4. 安装 [7-Zip](https://www.7-zip.org/)（免费开源）。选中 `.7z.001`，右键 → 7-Zip → 提取到当前位置。**不要**对每个分卷分别解压，只需打开 `.001`。
5. 解压后应看到 `SilverSwitch\SilverSwitch.exe`。如果 Windows 下载保护提示文件来自网络，可在文件属性中按需选择“解除锁定”；不确定来源时不要运行。

> GitHub 仓库页面只包含源码、教程和清单。2 GiB 的完整运行包只能放在 Release 附件，不能直接放在 Git 仓库文件里。

## 3. 第一次使用（当前是官服 → 切到 B服）

![工具界面](ui-preview.png)

1. **完全退出**：
   - 《白银之城》游戏窗口；
   - 官服启动器 `SilverPalaceLauncherCN.exe`；
   - 官服监控 `SilverPalaceMonitorCN.exe`；
   - 以及可能存在的 B 服启动器窗口。
   可在任务管理器确认没有 `SilverPalace*` 进程。
2. 双击 `SilverSwitch\SilverSwitch.exe`，同意 UAC 管理员提示。
3. 看界面顶部：
   - “游戏安装目录”应为你的实际游戏目录；
   - 状态行应显示“当前渠道：官服 · 准备就绪”。
   如果提示游戏/启动器仍在运行，先关闭。
4. 点击“**切换到 B 服**”，阅读确认提示，选择“是”。
5. 等待进度条到 100%。正常会看到类似日志：
   - 校验 B服快照 89 个文件；
   - 写入 B服渠道文件，移除旧渠道文件；
   - 首次部署 B服登录器。
6. 默认勾选“切换完成后启动对应登录器”。若已取消勾选，点底部“启动 B服登录器”。
7. 在弹出的 B 服启动器中，使用**你的哔哩哔哩账号**登录。首次从旧基础包升级时，B 服启动器可能会先在线更新游戏，请等它完成再点开始游戏。
8. 以后在游戏内发生版本更新也没关系：下次切换前，工具会把当前更新后的渠道文件保存为新的 B服快照。

> 此时不要点桌面上原来的官服快捷方式。它仍指向官服启动器，可能按官服清单校验或修复文件。切换到官服后该快捷方式才恢复原来的用途。

## 4. 切回官服

1. 再次完全退出 B 服启动器和游戏；
2. 运行 `SilverSwitch.exe`，确认状态行显示“当前渠道：B服”；
3. 点击“**切换到官服**”并确认；
4. 等待完成后，在官服启动器中用官服通行证登录。

官服启动器若提示更新/修复，按它自己的提示处理即可。

## 5. 回滚与核对

- **回滚到官服 / 回滚到 B服**：按上一次切换记录切回切换前的渠道，效果与手动反向切换相同。
- **核对当前渠道**：对当前渠道文件与对应快照逐一比较 SHA-256。如果启动器已自动更新，出现“不同”是正常的；下次切换时工具会先捕获最新状态。如果大量文件“缺失”或工具报错，请停止操作并保留 `data\channels` 目录。
- **打开快照目录**：查看 `data\channels\official`、`data\channels\bilibili` 的 `manifest.json` 与 `files`。

## 6. 快照、备份和恢复

- 每次切换前，当前渠道的覆盖文件都会保存到 `data\channels\<渠道>\files`。
- `data\state\last_switch.json` 记录最近一次切换；`data\state\pending.json` 表示切换尚未完整结束。
- 如果切换失败，程序会尝试用刚保存的原渠道快照自动恢复原渠道。
- 如果工具或系统在切换中途被强制结束，请**不要直接启动游戏**。先复制一份 `data\channels` 到安全位置，然后重新运行工具并尝试切回/重试。关键文件有：`SDKGamedata\Version\game.conf.dat`、`SilverPalace\Binaries\Win64\` 下对应渠道文件、`SilverPalace\Content\Paks\pakchunk0-Project-WindowsClient.*`。
- 不要手动改写 `manifest.json` 中的哈希；校验失败时工具会拒绝写入。

## 7. 常见问题

**Q：提示“请先完全退出《白银之城》的游戏和启动器”？**  
A：任务管理器关闭 `SilverPalaceLauncherCN`、`SilverPalaceMonitorCN`、`SilverPalaceClient-Win64-Shipping` 等进程，或者退出启动器的后台托盘后再点“重新检测/重试”。

**Q：B 服登录器部署失败，提示访问被拒绝？**  
A：用管理员身份运行 `SilverSwitch.exe`，并确认 `D:` 可写；若 `D:\SilverPalaceLauncherBilibili` 已被别的程序占用，请先关闭。也可以修改 `data\settings.json` 的 `BiliLauncherDir` 到你有权限的可写目录，再重启工具。

**Q：切到 B 服后桌面快捷方式还是官服？**  
A：是的。请从工具界面点击“启动 B服登录器”，或手动运行 `D:\SilverPalaceLauncherBilibili\Launcher.exe`。不要点错快捷方式。

**Q：官服与 B 服的账号能互通吗？**  
A：官方页面标注“B服与官服互通 / 官B同服”，这表示同一游戏世界/服互通，不代表账号可以相互登录或数据自动迁移。本工具不处理账号迁移。

**Q：B 服更新后，“核对当前渠道”显示不同？**  
A：启动器合法更新会改写渠道文件，属正常现象。不要修复或重置；下次切换会先保存当前状态。

**Q：这个工具是否修改反作弊或绕过登录？**  
A：没有。它只替换官方客户端在官服与 B 服两个渠道之间的文件版本，并调用对应官方启动器。账号登录由官方启动器/游戏完成。

**Q：官方升级后还能用吗？**  
A：不保证。游戏或启动器更新可能改变文件清单和启动流程。先查看本仓库的 Release Notes；如有新版本请换用新版工具。当前版本对应 2026-12-23 的官服与 B 服官方安装包。

## 8. 路径不同怎么办

当前发布归档是按常见默认路径预先配置的，适合以下布局：

| 项目 | 默认值 |
|---|---|
| 游戏目录 | `F:\SilverPalaceGames\Silver Palace` |
| 官服启动器目录 | `D:\SilverPalaceLauncherCN` |
| B服启动器目录 | `D:\SilverPalaceLauncherBilibili` |

如不一致，先**备份整个游戏目录和 `data` 目录**，然后：

1. 编辑解压目录中的 `data\settings.json`，填写你的 `GameDir`、`OfficialLauncherDir`、`BiliLauncherDir`；
2. 确认官服启动器本身保存的路径与 `GameDir` 一致（官方启动器的 `app.conf.dat` 与 `%APPDATA%\SilverPalaceLauncherCN\game_install_binding.conf.dat` 应指向同一目录）；
3. 运行 `SilverSwitch.Cli.exe inspect` 核对检测结果，再打开 GUI。

路径迁移属于高级用法；不建议把工具指向与当前官方/ B 服版本不同的客户端。

## 9. 安全提示

- 请从本仓库的 Releases 下载，不要相信网盘转载或陌生群文件。
- 不要在群里发送自己的游戏账号、验证码、登录令牌。工具本身不要求输入密码。
- 允许转换并不等于账号安全；第三方改文件工具可能违反游戏服务条款，请自行判断是否使用。
- 本工具不是官方软件。如果游戏公告或客服明确禁止第三方改文件，请遵守官方规则。
