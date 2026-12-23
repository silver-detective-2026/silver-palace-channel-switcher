using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace SilverSwitch.Core
{
    public class SwitchService
    {
        private const string ConfigRelativePath = "SDKGamedata/Version/game.conf.dat";
        private readonly RuntimeEnvironment _env;

        public SwitchService(RuntimeEnvironment env)
        {
            if (env == null)
                throw new ArgumentNullException("env");
            _env = env;
        }

        public RuntimeEnvironment Environment
        {
            get { return _env; }
        }

        public GameStatus Inspect()
        {
            GameStatus s = new GameStatus();
            s.GameDir = _env.GameDir;
            s.GameDirExists = !string.IsNullOrEmpty(_env.GameDir) && Directory.Exists(_env.GameDir);
            s.GameFilesPresent = RuntimeEnvironment.LooksLikeGameDir(_env.GameDir);
            s.ConfigPresent = !string.IsNullOrEmpty(_env.GameDir) && File.Exists(_env.ConfigPath);
            s.OfficialLauncherInstalled = IsOfficialLauncherInstalled();
            s.BiliLauncherInstalled = IsBiliLauncherInstalled();
            s.RunningProcesses = GetRunningGameProcesses();
            s.IsGameRunning = s.RunningProcesses.Count > 0;
            s.LastSwitch = ReadLastSwitch();
            s.Pending = ReadPending();
            try
            {
                if (s.ConfigPresent)
                {
                    s.CurrentChannel = ReadCurrentChannel();
                    s.CurrentChannelName = ChannelCatalog.DisplayName(s.CurrentChannel);
                }
            }
            catch (Exception ex)
            {
                s.ConfigError = ex.Message;
            }
            try
            {
                ChannelManifest om = LoadManifest(ChannelCatalog.Official);
                s.OfficialSnapshotCreatedAt = om.CreatedAt;
                s.OfficialSnapshotFileCount = om.Files.Count;
            }
            catch
            {
            }
            try
            {
                ChannelManifest bm = LoadManifest(ChannelCatalog.Bilibili);
                s.BiliSnapshotCreatedAt = bm.CreatedAt;
                s.BiliSnapshotFileCount = bm.Files.Count;
            }
            catch
            {
            }
            return s;
        }

        public string ReadCurrentChannel()
        {
            return ReadChannelFromConfigFile(_env.ConfigPath);
        }

        public string ReadChannelFromConfigFile(string configPath)
        {
            if (string.IsNullOrEmpty(configPath) || !File.Exists(configPath))
                throw new SwitchException("找不到游戏渠道配置：" + configPath);
            try
            {
                string json = JsonUtil.ReadJsonLine(configPath);
                object root = JsonUtil.DeserializeObject(json);
                Dictionary<string, object> d = JsonUtil.FindObject(root, "gamePackagePlatform");
                string channel = JsonUtil.GetString(d, "gamePackagePlatform");
                if (!ChannelCatalog.IsValid(channel))
                    throw new SwitchException("未知的渠道值：" + (channel ?? "(空)"));
                return channel;
            }
            catch (SwitchException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new SwitchException("读取 game.conf.dat 失败：" + ex.Message, ex);
            }
        }

        public ChannelManifest LoadManifest(string channel)
        {
            EnsureChannelName(channel);
            string path = _env.ManifestPath(channel);
            if (!File.Exists(path))
                throw new SwitchException("缺少" + ChannelCatalog.DisplayName(channel) + "快照清单：" + path);
            ChannelManifest m;
            try
            {
                m = JsonUtil.Deserialize<ChannelManifest>(File.ReadAllText(path, Encoding.UTF8));
            }
            catch (Exception ex)
            {
                throw new SwitchException("快照清单损坏：" + path + "；" + ex.Message, ex);
            }
            if (m == null || m.SchemaVersion != 1)
                throw new SwitchException("不支持的快照清单版本：" + path);
            if (m.Channel != channel)
                throw new SwitchException("快照清单渠道不匹配：" + path);
            if (m.Files == null || m.Files.Count == 0)
                throw new SwitchException("快照清单没有文件：" + path);
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long total = 0;
            foreach (FileEntry entry in m.Files)
            {
                string rel = PathUtil.NormalizeRelative(entry.Path);
                if (!seen.Add(rel))
                    throw new SwitchException("快照清单包含重复路径：" + rel);
                if (entry.Size < 0 || string.IsNullOrEmpty(entry.Sha256) || entry.Sha256.Length != 64)
                    throw new SwitchException("快照清单条目无效：" + rel);
                entry.Path = rel;
                entry.Sha256 = entry.Sha256.ToLowerInvariant();
                total += entry.Size;
            }
            m.TotalBytes = total;
            return m;
        }

        public void ValidateGameDirectory()
        {
            if (string.IsNullOrEmpty(_env.GameDir))
                throw new SwitchException("未检测到《白银之城》的安装目录。");
            if (!Directory.Exists(_env.GameDir))
                throw new SwitchException("游戏目录不存在：" + _env.GameDir);
            if (!File.Exists(Path.Combine(_env.GameDir, "SilverPalaceClient.exe"))
                || !File.Exists(Path.Combine(_env.GameDir, "SilverPalace", "Binaries", "Win64", "SilverPalaceClient-Win64-Shipping.exe")))
                throw new SwitchException("该目录看起来不是《白银之城》的 PC 版游戏目录：" + _env.GameDir);
            if (!File.Exists(_env.ConfigPath))
                throw new SwitchException("找不到 SDKGamedata\\Version\\game.conf.dat。");
        }

        public List<RunningProcessInfo> GetRunningGameProcesses()
        {
            List<RunningProcessInfo> result = new List<RunningProcessInfo>();
            string[] names =
            {
                "SilverPalaceClient",
                "SilverPalaceClient-Win64-Shipping",
                "SilverPalaceLauncherCN",
                "SilverPalaceMonitorCN"
            };
            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    string name = p.ProcessName;
                    bool knownName = false;
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (string.Equals(name, names[i], StringComparison.OrdinalIgnoreCase))
                        {
                            knownName = true;
                            break;
                        }
                    }
                    string path = null;
                    try
                    {
                        path = p.MainModule != null ? p.MainModule.FileName : null;
                    }
                    catch
                    {
                    }
                    bool underGame = !string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(_env.GameDir)
                        && path.StartsWith(_env.GameDir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase);
                    bool underLaunchers = false;
                    string[] launcherDirs = { _env.OfficialLauncherDir, _env.BiliLauncherDir };
                    for (int i = 0; i < launcherDirs.Length; i++)
                    {
                        string dir = launcherDirs[i];
                        if (!string.IsNullOrEmpty(dir) && !string.IsNullOrEmpty(path)
                            && path.StartsWith(dir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                        {
                            underLaunchers = true;
                            break;
                        }
                    }
                    if (knownName || underGame || underLaunchers)
                    {
                        result.Add(new RunningProcessInfo { Id = p.Id, Name = name, Path = path });
                    }
                }
                catch
                {
                }
                finally
                {
                    p.Dispose();
                }
            }
            return result;
        }

        public void EnsureNoGameProcesses()
        {
            List<RunningProcessInfo> list = GetRunningGameProcesses();
            if (list.Count == 0)
                return;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < list.Count && i < 6; i++)
            {
                if (i > 0) sb.Append("、");
                sb.Append(list[i].Name).Append(" (PID ").Append(list[i].Id).Append(")");
            }
            throw new SwitchException("请先完全退出《白银之城》的游戏和启动器后再切换。当前运行中：" + sb);
        }

        public SwitchOperationResult SwitchChannel(string targetChannel, IProgress<SwitchProgress> progress)
        {
            EnsureChannelName(targetChannel);
            Report(progress, "检查游戏安装", null, 1);
            ValidateGameDirectory();
            EnsureNoGameProcesses();
            string currentChannel = ReadCurrentChannel();
            if (currentChannel == targetChannel)
            {
                EnsureChannelRuntime(targetChannel, progress, 5, 90);
                Report(progress, "无需切换", "当前已是" + ChannelCatalog.DisplayName(targetChannel), 100);
                return new SwitchOperationResult
                {
                    Changed = false,
                    From = currentChannel,
                    To = targetChannel,
                    FilesWritten = 0,
                    FilesRemoved = 0,
                    Message = "当前已经是" + ChannelCatalog.DisplayName(targetChannel) + "，无需切换。"
                };
            }

            ChannelManifest currentSnapshot = LoadManifest(currentChannel);
            ChannelManifest targetSnapshot = LoadManifest(targetChannel);
            Report(progress, "校验目标快照", ChannelCatalog.DisplayName(targetChannel) + " · " + targetSnapshot.Files.Count + " 个文件", 3);
            VerifySnapshot(targetChannel, targetSnapshot, progress, 5, 15);
            EnsureChannelRuntime(targetChannel, progress, 20, 10);

            WritePending(currentChannel, targetChannel);
            ChannelManifest capturedSnapshot = null;
            bool mutationStarted = false;
            try
            {
                capturedSnapshot = CaptureSnapshot(currentChannel, currentSnapshot, progress, 30, 32);
                mutationStarted = true;
                ApplyCounts counts = ApplySnapshot(targetSnapshot, currentSnapshot, progress, 64, 33);
                string nowChannel = ReadCurrentChannel();
                if (nowChannel != targetChannel)
                    throw new SwitchException("切换后的渠道配置校验失败。");
                if (counts.Written == 0)
                    throw new SwitchException("没有写入任何目标渠道文件。");
                LastSwitchRecord record = new LastSwitchRecord
                {
                    From = currentChannel,
                    To = targetChannel,
                    At = NowIso()
                };
                WriteLastSwitch(record);
                DeletePending();
                Report(progress, "切换完成", ChannelCatalog.DisplayName(currentChannel) + " → " + ChannelCatalog.DisplayName(targetChannel), 100);
                return new SwitchOperationResult
                {
                    Changed = true,
                    From = currentChannel,
                    To = targetChannel,
                    FilesWritten = counts.Written,
                    FilesRemoved = counts.Removed,
                    SnapshotBackupPath = _env.ChannelDir(currentChannel),
                    Message = "已从" + ChannelCatalog.DisplayName(currentChannel) + "切换到" + ChannelCatalog.DisplayName(targetChannel)
                        + "，写入 " + counts.Written + " 个渠道文件，移除 " + counts.Removed + " 个旧渠道文件。已备份原渠道快照。"
                };
            }
            catch (Exception ex)
            {
                if (!mutationStarted)
                {
                    DeletePending();
                    if (ex is SwitchException)
                        throw;
                    throw new SwitchException("切换前准备失败，游戏文件未被修改：" + ex.Message, ex);
                }

                Exception rollbackError = null;
                try
                {
                    ChannelManifest rollbackManifest = LoadManifest(currentChannel);
                    ApplySnapshot(rollbackManifest, targetSnapshot, null, 0, 0);
                }
                catch (Exception rex)
                {
                    rollbackError = rex;
                }
                if (rollbackError == null)
                {
                    DeletePending();
                    throw new SwitchException("切换失败，已自动恢复为" + ChannelCatalog.DisplayName(currentChannel) + "。原因：" + ex.Message, ex);
                }
                throw new SwitchException("切换失败，而且自动恢复没有完成。请先不要启动游戏。原因：" + ex.Message
                    + "；恢复错误：" + rollbackError.Message, ex);
            }
        }

        public ChannelCompareResult CompareCurrentWithSnapshot(string channel)
        {
            EnsureChannelName(channel);
            ChannelManifest manifest = LoadManifest(channel);
            ChannelCompareResult result = new ChannelCompareResult
            {
                Channel = channel,
                Total = manifest.Files.Count,
                Examples = new List<string>()
            };
            foreach (FileEntry entry in manifest.Files)
            {
                string path = _env.GameFilePath(entry.Path);
                if (!File.Exists(path))
                {
                    result.Missing++;
                    AddExample(result, "缺失 " + entry.Path);
                    continue;
                }
                try
                {
                    string hash = HashUtil.Sha256File(path);
                    if (string.Equals(hash, entry.Sha256, StringComparison.OrdinalIgnoreCase))
                        result.Matching++;
                    else
                    {
                        result.Different++;
                        AddExample(result, "不同 " + entry.Path);
                    }
                }
                catch (Exception ex)
                {
                    result.Different++;
                    AddExample(result, "无法读取 " + entry.Path + "：" + ex.Message);
                }
            }
            return result;
        }

        public LaunchResult LaunchChannel(string channel, IProgress<SwitchProgress> progress)
        {
            EnsureChannelName(channel);
            ValidateGameDirectory();
            string current = ReadCurrentChannel();
            if (current != channel)
                throw new SwitchException("当前游戏是" + ChannelCatalog.DisplayName(current) + "，不能直接按"
                    + ChannelCatalog.DisplayName(channel) + "方式启动。请先执行切换。");
            EnsureChannelRuntime(channel, progress, 5, 85);
            string launcherDir = _env.LauncherDirFor(channel);
            string launcher = Path.Combine(launcherDir, "Launcher.exe");
            if (!File.Exists(launcher))
                throw new SwitchException("找不到启动器：" + launcher);
            Report(progress, "正在启动" + ChannelCatalog.DisplayName(channel) + "登录器", launcher, 95);
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = launcher;
            psi.WorkingDirectory = launcherDir;
            psi.UseShellExecute = true;
            psi.Verb = "runas";
            if (channel == ChannelCatalog.Official)
                psi.Arguments = "--from-shortcut";
            try
            {
                Process.Start(psi);
                Report(progress, "登录器已启动", ChannelCatalog.DisplayName(channel) + " · 请在新窗口中登录", 100);
                return new LaunchResult { Started = true, LauncherPath = launcher, Message = "已启动" + ChannelCatalog.DisplayName(channel) + "登录器。" };
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223)
                    return new LaunchResult { Started = false, LauncherPath = launcher, Message = "已取消管理员授权，未启动登录器。" };
                throw new SwitchException("启动器启动失败：" + ex.Message, ex);
            }
        }

        public void VerifySnapshotFile(string channel, ChannelManifest manifest, IProgress<SwitchProgress> progress,
            int basePercent, int spanPercent)
        {
            EnsureChannelName(channel);
            VerifySnapshot(channel, manifest, progress, basePercent, spanPercent);
        }

        public bool IsOfficialLauncherInstalled()
        {
            return !string.IsNullOrEmpty(_env.OfficialLauncherDir)
                && File.Exists(Path.Combine(_env.OfficialLauncherDir, "Launcher.exe"));
        }

        public bool IsBiliLauncherInstalled()
        {
            try
            {
                if (string.IsNullOrEmpty(_env.BiliLauncherDir))
                    return false;
                if (!File.Exists(Path.Combine(_env.BiliLauncherDir, "Launcher.exe")))
                    return false;
                foreach (string dir in Directory.GetDirectories(_env.BiliLauncherDir))
                {
                    if (File.Exists(Path.Combine(dir, "SilverPalaceLauncherCN.exe"))
                        && File.Exists(Path.Combine(dir, "SilverPalaceMonitorCN.exe")))
                        return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        private void EnsureChannelRuntime(string channel, IProgress<SwitchProgress> progress, int basePercent, int spanPercent)
        {
            if (channel == ChannelCatalog.Official)
            {
                if (!IsOfficialLauncherInstalled())
                    throw new SwitchException("未找到官服启动器（" + _env.OfficialLauncherDir + "\\Launcher.exe）。请先安装官服启动器。");
                EnsureBinding(channel);
                Report(progress, "官服启动器已就绪", _env.OfficialLauncherDir, basePercent + spanPercent);
                return;
            }

            if (!IsBiliLauncherInstalled())
                InstallBiliLauncher(progress, basePercent, spanPercent);
            else
                Report(progress, "B服启动器已就绪", _env.BiliLauncherDir, basePercent + spanPercent);
            EnsureBinding(channel);
        }

        private void EnsureBinding(string channel)
        {
            string dataDir = _env.AppDataDirFor(channel);
            Directory.CreateDirectory(dataDir);
            object[] binding = new object[]
            {
                new Dictionary<string, object>
                {
                    { "SilverPalacerPath", _env.GameDir },
                    { "version", 1 }
                }
            };
            string json = JsonUtil.Serialize(binding);
            string text = json + "\n" + JsonUtil.Sha256Hex(json);
            string path = Path.Combine(dataDir, "game_install_binding.conf.dat");
            PathUtil.WriteTextAtomic(path, text);
        }

        private void InstallBiliLauncher(IProgress<SwitchProgress> progress, int basePercent, int spanPercent)
        {
            string source = _env.BundledLauncherDir;
            if (string.IsNullOrEmpty(source) || !File.Exists(Path.Combine(source, "Launcher.exe")))
                throw new SwitchException("内置的 B 服启动器包缺失：" + source);
            if (!HasLauncherCore(source))
                throw new SwitchException("内置的 B 服启动器包不完整：" + source);
            string dest = _env.BiliLauncherDir;
            if (PathUtil.PathEquals(source, dest))
                throw new SwitchException("B 服启动器安装目录不能与内置包目录相同。");
            Report(progress, "首次切换：部署 B 服登录器", dest, basePercent);
            List<string> files = new List<string>();
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
                files.Add(file);
            long total = 0;
            foreach (string file in files)
                total += new FileInfo(file).Length;
            long done = 0;
            foreach (string src in files)
            {
                string rel = PathUtil.RelativeWithSlashes(source, src);
                string dst = PathUtil.CombineUnderRoot(dest, rel);
                CopyFileSimple(src, dst, delegate(long n)
                {
                    done += n;
                    ReportBytes(progress, "部署 B 服登录器", rel, basePercent, spanPercent, done, total);
                });
            }
            if (!IsBiliLauncherInstalled())
                throw new SwitchException("B 服启动器部署后校验失败：" + dest);
            Report(progress, "B服启动器部署完成", dest, basePercent + spanPercent);
        }

        private static bool HasLauncherCore(string dir)
        {
            foreach (string sub in Directory.GetDirectories(dir))
            {
                if (File.Exists(Path.Combine(sub, "SilverPalaceLauncherCN.exe"))
                    && File.Exists(Path.Combine(sub, "SilverPalaceMonitorCN.exe")))
                    return true;
            }
            return false;
        }

        private ChannelManifest CaptureSnapshot(string channel, ChannelManifest currentManifest,
            IProgress<SwitchProgress> progress, int basePercent, int spanPercent)
        {
            long total = 0;
            foreach (FileEntry entry in currentManifest.Files)
            {
                string src = _env.GameFilePath(entry.Path);
                if (!File.Exists(src))
                    throw new SwitchException("当前渠道文件缺失：" + entry.Path + "。请先启动当前渠道并修复游戏，再尝试切换。");
                total += new FileInfo(src).Length;
            }
            string channelDir = _env.ChannelDir(channel);
            string tempDir = channelDir + ".capture-" + Guid.NewGuid().ToString("N");
            string tempFiles = Path.Combine(tempDir, "files");
            Directory.CreateDirectory(tempFiles);
            string stage = "备份" + ChannelCatalog.DisplayName(channel) + "渠道快照";
            long done = 0;
            List<FileEntry> newFiles = new List<FileEntry>();
            try
            {
                foreach (FileEntry entry in currentManifest.Files)
                {
                    string src = _env.GameFilePath(entry.Path);
                    string dst = PathUtil.CombineUnderRoot(tempFiles, entry.Path);
                    long size;
                    string hash = CopyFileWithHash(src, dst, null, delegate(long n)
                    {
                        done += n;
                        ReportBytes(progress, stage, entry.Path, basePercent, spanPercent, done, total);
                    }, out size);
                    newFiles.Add(new FileEntry { Path = entry.Path, Size = size, Sha256 = hash });
                }

                ChannelManifest captured = new ChannelManifest
                {
                    SchemaVersion = 1,
                    Channel = channel,
                    DisplayName = ChannelCatalog.DisplayName(channel),
                    Note = "切换前从游戏目录自动捕获的" + ChannelCatalog.DisplayName(channel) + "渠道文件",
                    CreatedAt = NowIso(),
                    TotalBytes = total,
                    Files = newFiles
                };
                File.WriteAllText(Path.Combine(tempDir, "manifest.json"), JsonUtil.Serialize(captured), new UTF8Encoding(false));
                CommitSnapshotDirectory(channelDir, tempDir);
                return captured;
            }
            catch
            {
                try
                {
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
                catch
                {
                }
                throw;
            }
        }

        private void CommitSnapshotDirectory(string channelDir, string tempDir)
        {
            string oldDir = channelDir + ".old-" + Guid.NewGuid().ToString("N");
            bool movedOld = false;
            if (Directory.Exists(channelDir))
            {
                Directory.Move(channelDir, oldDir);
                movedOld = true;
            }
            try
            {
                Directory.Move(tempDir, channelDir);
            }
            catch
            {
                if (movedOld && !Directory.Exists(channelDir) && Directory.Exists(oldDir))
                {
                    try
                    {
                        Directory.Move(oldDir, channelDir);
                    }
                    catch
                    {
                    }
                }
                throw;
            }
            if (movedOld)
            {
                try
                {
                    Directory.Delete(oldDir, true);
                }
                catch
                {
                }
            }
        }

        private ApplyCounts ApplySnapshot(ChannelManifest target, ChannelManifest current,
            IProgress<SwitchProgress> progress, int basePercent, int spanPercent)
        {
            HashSet<string> targetPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long total = 0;
            FileEntry configEntry = null;
            foreach (FileEntry entry in target.Files)
            {
                string rel = PathUtil.NormalizeRelative(entry.Path);
                targetPaths.Add(rel);
                total += entry.Size;
                if (string.Equals(rel, ConfigRelativePath, StringComparison.OrdinalIgnoreCase))
                    configEntry = entry;
            }
            if (configEntry == null)
                throw new SwitchException("目标快照缺少渠道配置文件 game.conf.dat。");

            long done = 0;
            int written = 0;
            int removed = 0;
            string stage = "写入" + ChannelCatalog.DisplayName(target.Channel) + "渠道文件";
            foreach (FileEntry entry in target.Files)
            {
                if (string.Equals(entry.Path, ConfigRelativePath, StringComparison.OrdinalIgnoreCase))
                    continue;
                CopyEntryFromSnapshot(target.Channel, entry, progress, stage, basePercent, spanPercent, ref done, total);
                written++;
            }

            foreach (FileEntry entry in current.Files)
            {
                string rel = PathUtil.NormalizeRelative(entry.Path);
                if (string.Equals(rel, ConfigRelativePath, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (targetPaths.Contains(rel))
                    continue;
                string dest = _env.GameFilePath(rel);
                if (File.Exists(dest))
                {
                    PathUtil.DeleteFileIfExists(dest);
                    removed++;
                }
            }

            CopyEntryFromSnapshot(target.Channel, configEntry, progress, stage, basePercent, spanPercent, ref done, total);
            written++;
            Report(progress, stage + "完成", "写入 " + written + " 个，移除 " + removed + " 个", basePercent + spanPercent);
            return new ApplyCounts { Written = written, Removed = removed };
        }

        private void CopyEntryFromSnapshot(string channel, FileEntry entry, IProgress<SwitchProgress> progress,
            string stage, int basePercent, int spanPercent, ref long done, long total)
        {
            string src = _env.SnapshotFilePath(channel, entry.Path);
            if (!File.Exists(src))
                throw new SwitchException("目标快照缺少文件：" + entry.Path);
            string dst = _env.GameFilePath(entry.Path);
            long copiedDone = done;
            long size;
            string actualHash = CopyFileWithHash(src, dst, entry.Sha256, delegate(long n)
            {
                copiedDone += n;
                ReportBytes(progress, stage, entry.Path, basePercent, spanPercent, copiedDone, total);
            }, out size);
            done = copiedDone;
            if (size != entry.Size || !string.Equals(actualHash, entry.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new SwitchException("复制后校验不一致：" + entry.Path);
        }

        private void VerifySnapshot(string channel, ChannelManifest manifest, IProgress<SwitchProgress> progress,
            int basePercent, int spanPercent)
        {
            long total = manifest.TotalBytes;
            if (total <= 0)
            {
                foreach (FileEntry entry in manifest.Files)
                    total += entry.Size;
            }
            long done = 0;
            string stage = "校验" + ChannelCatalog.DisplayName(channel) + "快照";
            foreach (FileEntry entry in manifest.Files)
            {
                string path = _env.SnapshotFilePath(channel, entry.Path);
                if (!File.Exists(path))
                    throw new SwitchException("快照缺少文件：" + entry.Path);
                long length = new FileInfo(path).Length;
                if (length != entry.Size)
                    throw new SwitchException("快照文件大小不符：" + entry.Path);
                string hash;
                try
                {
                    hash = HashUtil.Sha256File(path);
                }
                catch (Exception ex)
                {
                    throw new SwitchException("无法读取快照文件：" + entry.Path + "；" + ex.Message, ex);
                }
                if (!string.Equals(hash, entry.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new SwitchException("快照文件 SHA-256 不符：" + entry.Path);
                done += entry.Size;
                ReportBytes(progress, stage, entry.Path, basePercent, spanPercent, done, total);
            }
            string configPath = _env.SnapshotFilePath(channel, ConfigRelativePath);
            string innerChannel = ReadChannelFromConfigFile(configPath);
            if (innerChannel != channel)
                throw new SwitchException("快照内的 game.conf.dat 渠道与清单不一致。");
        }

        private static string CopyFileWithHash(string src, string dst, string expectedHash, Action<long> onBytes, out long size)
        {
            string dir = Path.GetDirectoryName(dst);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            string tmp = dst + ".silverswitch.tmp";
            if (File.Exists(tmp))
                PathUtil.DeleteFileIfExists(tmp);
            long totalRead = 0;
            string actualHash;
            using (SHA256 sha = SHA256.Create())
            using (FileStream input = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.Read, 4 * 1024 * 1024, FileOptions.SequentialScan))
            using (FileStream output = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4 * 1024 * 1024))
            {
                byte[] buffer = new byte[4 * 1024 * 1024];
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, read);
                    sha.TransformBlock(buffer, 0, read, null, 0);
                    totalRead += read;
                    if (onBytes != null)
                        onBytes(read);
                }
                sha.TransformFinalBlock(new byte[0], 0, 0);
                actualHash = HashUtil.ToHex(sha.Hash);
                output.Flush(true);
            }
            size = totalRead;
            if (!string.IsNullOrEmpty(expectedHash)
                && !string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
            {
                PathUtil.DeleteFileIfExists(tmp);
                throw new SwitchException("快照文件 SHA-256 校验失败：" + src);
            }
            if (File.Exists(dst))
            {
                try
                {
                    File.Replace(tmp, dst, null, true);
                }
                catch
                {
                    PathUtil.DeleteFileIfExists(dst);
                    File.Move(tmp, dst);
                }
            }
            else
            {
                File.Move(tmp, dst);
            }
            return actualHash;
        }

        private static void CopyFileSimple(string src, string dst, Action<long> onBytes)
        {
            string dir = Path.GetDirectoryName(dst);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            string tmp = dst + ".silverswitch.tmp";
            if (File.Exists(tmp))
                PathUtil.DeleteFileIfExists(tmp);
            using (FileStream input = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, FileOptions.SequentialScan))
            using (FileStream output = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 1024))
            {
                byte[] buffer = new byte[1024 * 1024];
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, read);
                    if (onBytes != null)
                        onBytes(read);
                }
                output.Flush(true);
            }
            if (File.Exists(dst))
            {
                try
                {
                    File.Replace(tmp, dst, null, true);
                }
                catch
                {
                    PathUtil.DeleteFileIfExists(dst);
                    File.Move(tmp, dst);
                }
            }
            else
            {
                File.Move(tmp, dst);
            }
        }

        private void WriteLastSwitch(LastSwitchRecord record)
        {
            PathUtil.WriteTextAtomic(Path.Combine(_env.StateRoot, "last_switch.json"), JsonUtil.Serialize(record));
        }

        public LastSwitchRecord ReadLastSwitch()
        {
            try
            {
                string path = Path.Combine(_env.StateRoot, "last_switch.json");
                if (!File.Exists(path))
                    return null;
                return JsonUtil.Deserialize<LastSwitchRecord>(File.ReadAllText(path, Encoding.UTF8));
            }
            catch
            {
                return null;
            }
        }

        private void WritePending(string from, string to)
        {
            PendingSwitchRecord p = new PendingSwitchRecord { From = from, To = to, StartedAt = NowIso() };
            PathUtil.WriteTextAtomic(Path.Combine(_env.StateRoot, "pending.json"), JsonUtil.Serialize(p));
        }

        public PendingSwitchRecord ReadPending()
        {
            try
            {
                string path = Path.Combine(_env.StateRoot, "pending.json");
                if (!File.Exists(path))
                    return null;
                return JsonUtil.Deserialize<PendingSwitchRecord>(File.ReadAllText(path, Encoding.UTF8));
            }
            catch
            {
                return null;
            }
        }

        private void DeletePending()
        {
            try
            {
                string path = Path.Combine(_env.StateRoot, "pending.json");
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
            }
        }

        private static void EnsureChannelName(string channel)
        {
            if (!ChannelCatalog.IsValid(channel))
                throw new SwitchException("不支持的渠道：" + channel);
        }

        private static void AddExample(ChannelCompareResult result, string text)
        {
            if (result.Examples.Count < 8)
                result.Examples.Add(text);
        }

        private static string NowIso()
        {
            return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
        }

        private static void Report(IProgress<SwitchProgress> progress, string stage, string detail, int percent)
        {
            if (progress == null)
                return;
            if (percent < 0) percent = 0;
            if (percent > 100) percent = 100;
            progress.Report(new SwitchProgress { Stage = stage, Detail = detail, Percent = percent });
        }

        private static void ReportBytes(IProgress<SwitchProgress> progress, string stage, string detail,
            int basePercent, int spanPercent, long done, long total)
        {
            if (progress == null)
                return;
            int pct = basePercent;
            if (total > 0)
                pct = basePercent + (int)((double)spanPercent * Math.Min(done, total) / total);
            Report(progress, stage, detail, pct);
        }

        private sealed class ApplyCounts
        {
            public int Written;
            public int Removed;
        }
    }
}
