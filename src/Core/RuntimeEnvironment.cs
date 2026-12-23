using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace SilverSwitch.Core
{
    public class RuntimeEnvironment
    {
        public string AppRoot { get; set; }
        public string DataRoot { get; set; }
        public string ChannelsRoot { get; set; }
        public string StateRoot { get; set; }
        public string BundledLauncherDir { get; set; }
        public string GameDir { get; set; }
        public string OfficialLauncherDir { get; set; }
        public string BiliLauncherDir { get; set; }
        public string OfficialDataDir { get; set; }
        public string BiliDataDir { get; set; }
        public string ProfilePath { get; set; }
        public bool IsTestProfile { get; set; }

        public static RuntimeEnvironment Load(string profilePath)
        {
            RuntimeEnvironment env = new RuntimeEnvironment();
            env.AppRoot = PathUtil.TrimTrailingSeparator(AppDomain.CurrentDomain.BaseDirectory);
            env.SetDataRoot(Path.Combine(env.AppRoot, "data"));
            env.BundledLauncherDir = Path.Combine(env.DataRoot, "bilibili-launcher");
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            env.OfficialDataDir = Path.Combine(roaming, "SilverPalaceLauncherCN");
            env.BiliDataDir = Path.Combine(roaming, "SilverPalaceLauncherBilibili");

            if (!string.IsNullOrEmpty(profilePath))
            {
                env.ProfilePath = Path.GetFullPath(profilePath);
                env.IsTestProfile = true;
                env.ApplyOverrides(env.ReadOverrides(env.ProfilePath));
            }
            else
            {
                string settingsPath = Path.Combine(env.DataRoot, "settings.json");
                if (File.Exists(settingsPath))
                    env.ApplyOverrides(env.ReadOverrides(settingsPath));
            }

            env.NormalizeAllPaths();
            env.DetectMissingPaths();
            env.NormalizeAllPaths();
            return env;
        }

        public void SetDataRoot(string dataRoot)
        {
            DataRoot = PathUtil.TrimTrailingSeparator(dataRoot);
            ChannelsRoot = Path.Combine(DataRoot, "channels");
            StateRoot = Path.Combine(DataRoot, "state");
            BundledLauncherDir = Path.Combine(DataRoot, "bilibili-launcher");
        }

        private Dictionary<string, object> ReadOverrides(string path)
        {
            if (!File.Exists(path))
                throw new SwitchException("找不到配置文件：" + path);
            try
            {
                Dictionary<string, object> root =
                    JsonUtil.DeserializeObject(File.ReadAllText(path, Encoding.UTF8)) as Dictionary<string, object>;
                if (root == null)
                    throw new SwitchException("配置文件格式不正确：" + path);
                return root;
            }
            catch (SwitchException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new SwitchException("读取配置文件失败：" + path + "；" + ex.Message, ex);
            }
        }

        private void ApplyOverrides(Dictionary<string, object> d)
        {
            if (d == null)
                return;
            string value;
            value = Get(d, "DataRoot");
            if (!string.IsNullOrEmpty(value))
                SetDataRoot(value);
            value = Get(d, "ChannelsRoot");
            if (!string.IsNullOrEmpty(value))
                ChannelsRoot = value;
            value = Get(d, "StateRoot");
            if (!string.IsNullOrEmpty(value))
                StateRoot = value;
            value = Get(d, "BundledLauncherDir");
            if (!string.IsNullOrEmpty(value))
                BundledLauncherDir = value;
            value = Get(d, "GameDir");
            if (!string.IsNullOrEmpty(value))
                GameDir = value;
            value = Get(d, "OfficialLauncherDir");
            if (!string.IsNullOrEmpty(value))
                OfficialLauncherDir = value;
            value = Get(d, "BiliLauncherDir");
            if (!string.IsNullOrEmpty(value))
                BiliLauncherDir = value;
            value = Get(d, "OfficialDataDir");
            if (!string.IsNullOrEmpty(value))
                OfficialDataDir = value;
            value = Get(d, "BiliDataDir");
            if (!string.IsNullOrEmpty(value))
                BiliDataDir = value;
        }

        private static string Get(Dictionary<string, object> d, string key)
        {
            object v;
            if (d.TryGetValue(key, out v) && v != null)
                return Convert.ToString(v);
            return null;
        }

        private void NormalizeAllPaths()
        {
            AppRoot = SafeFullPath(AppRoot);
            DataRoot = SafeFullPath(DataRoot);
            ChannelsRoot = SafeFullPath(ChannelsRoot);
            StateRoot = SafeFullPath(StateRoot);
            BundledLauncherDir = SafeFullPath(BundledLauncherDir);
            GameDir = SafeFullPath(GameDir);
            OfficialLauncherDir = SafeFullPath(OfficialLauncherDir);
            BiliLauncherDir = SafeFullPath(BiliLauncherDir);
            OfficialDataDir = SafeFullPath(OfficialDataDir);
            BiliDataDir = SafeFullPath(BiliDataDir);
        }

        private static string SafeFullPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;
            try
            {
                return PathUtil.TrimTrailingSeparator(path);
            }
            catch
            {
                return path.TrimEnd('\\', '/');
            }
        }

        private void DetectMissingPaths()
        {
            if (string.IsNullOrEmpty(GameDir))
            {
                string fromOfficial = TryReadGamePathFromBinding(OfficialDataDir);
                if (!string.IsNullOrEmpty(fromOfficial) && Directory.Exists(fromOfficial))
                    GameDir = fromOfficial;
                else
                {
                    string fromBili = TryReadGamePathFromBinding(BiliDataDir);
                    if (!string.IsNullOrEmpty(fromBili) && Directory.Exists(fromBili))
                        GameDir = fromBili;
                }
            }
            if (string.IsNullOrEmpty(GameDir))
            {
                foreach (string root in FixedDriveRoots())
                {
                    string a = Path.Combine(root, "SilverPalaceGames", "Silver Palace");
                    if (LooksLikeGameDir(a)) { GameDir = a; break; }
                    string b = Path.Combine(root, "SilverPalaceGamesBilibili", "Silver Palace BiliBili");
                    if (LooksLikeGameDir(b)) { GameDir = b; break; }
                }
            }

            if (string.IsNullOrEmpty(OfficialLauncherDir))
            {
                OfficialLauncherDir = DetectOfficialLauncher();
            }

            if (string.IsNullOrEmpty(BiliLauncherDir))
            {
                if (!string.IsNullOrEmpty(OfficialLauncherDir)
                    && string.Equals(Path.GetFileName(OfficialLauncherDir), "SilverPalaceLauncherCN", StringComparison.OrdinalIgnoreCase))
                {
                    string parent = Path.GetDirectoryName(OfficialLauncherDir);
                    if (!string.IsNullOrEmpty(parent))
                        BiliLauncherDir = Path.Combine(parent, "SilverPalaceLauncherBilibili");
                }
                if (string.IsNullOrEmpty(BiliLauncherDir))
                {
                    foreach (string root in FixedDriveRoots())
                    {
                        string candidate = Path.Combine(root, "SilverPalaceLauncherBilibili");
                        if (File.Exists(Path.Combine(candidate, "Launcher.exe")))
                        {
                            BiliLauncherDir = candidate;
                            break;
                        }
                    }
                }
                if (string.IsNullOrEmpty(BiliLauncherDir))
                    BiliLauncherDir = Path.Combine(AppRoot, "runtime", "SilverPalaceLauncherBilibili");
            }
        }

        public static string TryReadGamePathFromBinding(string dataDir)
        {
            try
            {
                if (string.IsNullOrEmpty(dataDir))
                    return null;
                string path = Path.Combine(dataDir, "game_install_binding.conf.dat");
                if (!File.Exists(path))
                    return null;
                object root = JsonUtil.ReadJsonLineObject(path);
                Dictionary<string, object> obj = JsonUtil.FindObject(root, "SilverPalacerPath");
                return JsonUtil.GetString(obj, "SilverPalacerPath");
            }
            catch
            {
                return null;
            }
        }

        public static bool LooksLikeGameDir(string dir)
        {
            try
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                    return false;
                return File.Exists(Path.Combine(dir, "SilverPalaceClient.exe"))
                    && File.Exists(Path.Combine(dir, "SilverPalace", "Binaries", "Win64", "SilverPalaceClient-Win64-Shipping.exe"))
                    && File.Exists(Path.Combine(dir, "SDKGamedata", "Version", "game.conf.dat"));
            }
            catch
            {
                return false;
            }
        }

        private static string DetectOfficialLauncher()
        {
            foreach (string root in FixedDriveRoots())
            {
                string candidate = Path.Combine(root, "SilverPalaceLauncherCN");
                if (File.Exists(Path.Combine(candidate, "Launcher.exe")))
                    return candidate;
            }
            string fromRegistry = TryGetOfficialLauncherFromRegistry();
            if (!string.IsNullOrEmpty(fromRegistry))
                return fromRegistry;
            return null;
        }

        private static string TryGetOfficialLauncherFromRegistry()
        {
            string[] roots =
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };
            foreach (string root in roots)
            {
                try
                {
                    using (RegistryKey baseKey = Registry.LocalMachine.OpenSubKey(root))
                    {
                        if (baseKey == null)
                            continue;
                        foreach (string subName in baseKey.GetSubKeyNames())
                        {
                            try
                            {
                                using (RegistryKey sub = baseKey.OpenSubKey(subName))
                                {
                                    if (sub == null)
                                        continue;
                                    string display = Convert.ToString(sub.GetValue("DisplayName"));
                                    if (string.IsNullOrEmpty(display) || display.IndexOf("白银之城", StringComparison.Ordinal) < 0)
                                        continue;
                                    string loc = Convert.ToString(sub.GetValue("InstallLocation"));
                                    if (!string.IsNullOrEmpty(loc))
                                    {
                                        loc = loc.Trim().Trim('"');
                                        if (File.Exists(Path.Combine(loc, "Launcher.exe")))
                                            return PathUtil.TrimTrailingSeparator(loc);
                                    }
                                    string icon = Convert.ToString(sub.GetValue("DisplayIcon"));
                                    if (!string.IsNullOrEmpty(icon) && File.Exists(icon))
                                    {
                                        string dir = Path.GetDirectoryName(icon);
                                        if (!string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, "Launcher.exe")))
                                            return PathUtil.TrimTrailingSeparator(dir);
                                    }
                                }
                            }
                            catch
                            {
                            }
                        }
                    }
                }
                catch
                {
                }
            }
            return null;
        }

        private static IEnumerable<string> FixedDriveRoots()
        {
            DriveInfo[] drives;
            try
            {
                drives = DriveInfo.GetDrives();
            }
            catch
            {
                yield break;
            }
            foreach (DriveInfo d in drives)
            {
                bool usable = false;
                try
                {
                    usable = d.IsReady && (d.DriveType == DriveType.Fixed || d.DriveType == DriveType.Removable);
                }
                catch
                {
                }
                if (usable)
                    yield return d.RootDirectory.FullName;
            }
        }

        public string ConfigPath
        {
            get { return Path.Combine(GameDir ?? string.Empty, "SDKGamedata", "Version", "game.conf.dat"); }
        }

        public string ChannelDir(string channel)
        {
            return Path.Combine(ChannelsRoot, channel);
        }

        public string SnapshotFilesDir(string channel)
        {
            return Path.Combine(ChannelsRoot, channel, "files");
        }

        public string ManifestPath(string channel)
        {
            return Path.Combine(ChannelsRoot, channel, "manifest.json");
        }

        public string SnapshotFilePath(string channel, string relative)
        {
            return PathUtil.CombineUnderRoot(SnapshotFilesDir(channel), relative);
        }

        public string GameFilePath(string relative)
        {
            return PathUtil.CombineUnderRoot(GameDir, relative);
        }

        public string LauncherDirFor(string channel)
        {
            return channel == ChannelCatalog.Bilibili ? BiliLauncherDir : OfficialLauncherDir;
        }

        public string AppDataDirFor(string channel)
        {
            return channel == ChannelCatalog.Bilibili ? BiliDataDir : OfficialDataDir;
        }

        public void SaveUserSettings()
        {
            if (IsTestProfile)
                return;
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["GameDir"] = GameDir;
            d["OfficialLauncherDir"] = OfficialLauncherDir;
            d["BiliLauncherDir"] = BiliLauncherDir;
            PathUtil.WriteTextAtomic(Path.Combine(DataRoot, "settings.json"), JsonUtil.Serialize(d));
        }
    }

    public static class ChannelCatalog
    {
        public const string Official = "official";
        public const string Bilibili = "bilibili";

        public static bool IsValid(string channel)
        {
            return channel == Official || channel == Bilibili;
        }

        public static string DisplayName(string channel)
        {
            if (channel == Official)
                return "官服";
            if (channel == Bilibili)
                return "B服";
            return "未知";
        }
    }
}
