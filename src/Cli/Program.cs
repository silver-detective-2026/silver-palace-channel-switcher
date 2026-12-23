using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SilverSwitch.Core;

namespace SilverSwitch.Cli
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = new UTF8Encoding(false);
            }
            catch
            {
            }
            try
            {
                return Run(args);
            }
            catch (SwitchException ex)
            {
                Console.Error.WriteLine("错误：" + ex.Message);
                return 1;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("未预期错误：" + ex.ToString());
                return 1;
            }
        }

        private static int Run(string[] args)
        {
            if (args.Length == 0 || args[0] == "--help" || args[0] == "-h" || args[0] == "help")
            {
                PrintHelp();
                return 0;
            }

            string command = args[0].ToLowerInvariant();
            string config = null;
            string to = null;
            string compareChannel = null;
            bool launch = false;
            bool json = false;
            for (int i = 1; i < args.Length; i++)
            {
                if (args[i] == "--config" && i + 1 < args.Length) config = args[++i];
                else if (args[i] == "--to" && i + 1 < args.Length) to = args[++i].ToLowerInvariant();
                else if (args[i] == "--channel" && i + 1 < args.Length) compareChannel = args[++i].ToLowerInvariant();
                else if (args[i] == "--launch") launch = true;
                else if (args[i] == "--json") json = true;
                else throw new SwitchException("不认识的参数：" + args[i]);
            }

            RuntimeEnvironment env = RuntimeEnvironment.Load(config);
            SwitchService svc = new SwitchService(env);

            if (command == "inspect")
            {
                GameStatus s = svc.Inspect();
                if (json)
                {
                    Console.WriteLine(JsonUtil.Serialize(s));
                }
                else
                {
                    PrintStatus(env, s);
                }
                return 0;
            }
            if (command == "switch")
            {
                if (!ChannelCatalog.IsValid(to))
                    throw new SwitchException("switch 需要 --to official 或 --to bilibili。");
                SimpleProgress progress = new SimpleProgress();
                SwitchOperationResult result = svc.SwitchChannel(to, progress);
                progress.Finish();
                Console.WriteLine(result.Message);
                if (launch)
                {
                    Console.WriteLine("正在启动登录器...");
                    LaunchResult lr = svc.LaunchChannel(svc.ReadCurrentChannel(), progress);
                    Console.WriteLine(lr.Message);
                }
                return 0;
            }
            if (command == "rollback")
            {
                LastSwitchRecord last = svc.ReadLastSwitch();
                if (last == null || !ChannelCatalog.IsValid(last.From))
                    throw new SwitchException("没有可用的上次切换记录。");
                SimpleProgress progress = new SimpleProgress();
                SwitchOperationResult result = svc.SwitchChannel(last.From, progress);
                progress.Finish();
                Console.WriteLine("回滚到" + ChannelCatalog.DisplayName(last.From) + "：" + result.Message);
                if (launch)
                    Console.WriteLine(svc.LaunchChannel(svc.ReadCurrentChannel(), progress).Message);
                return 0;
            }
            if (command == "compare")
            {
                string channel = compareChannel;
                if (!ChannelCatalog.IsValid(channel)) channel = svc.ReadCurrentChannel();
                ChannelCompareResult result = svc.CompareCurrentWithSnapshot(channel);
                Console.WriteLine("渠道：" + ChannelCatalog.DisplayName(channel));
                Console.WriteLine("总计：" + result.Total + "，匹配：" + result.Matching + "，缺失：" + result.Missing + "，不同：" + result.Different);
                foreach (string example in result.Examples)
                    Console.WriteLine("  " + example);
                return (result.Missing == 0 && result.Different == 0) ? 0 : 2;
            }
            if (command == "verify")
            {
                SimpleProgress progress = new SimpleProgress();
                svc.ValidateGameDirectory();
                foreach (string channel in new[] { ChannelCatalog.Official, ChannelCatalog.Bilibili })
                {
                    ChannelManifest manifest = svc.LoadManifest(channel);
                    svc.VerifySnapshotFile(channel, manifest, progress, 0, 100);
                    progress.Finish();
                    Console.WriteLine(ChannelCatalog.DisplayName(channel) + "快照校验通过："
                        + manifest.Files.Count + " 个文件，" + manifest.TotalBytes + " 字节。");
                }
                GameStatus s = svc.Inspect();
                Console.WriteLine("当前渠道：" + ChannelCatalog.DisplayName(s.CurrentChannel));
                return 0;
            }
            throw new SwitchException("未知命令：" + command);
        }

        private static void PrintHelp()
        {
            Console.WriteLine("SilverSwitch CLI — 白银之城 官服/B服 渠道转换器");
            Console.WriteLine("用法：");
            Console.WriteLine("  SilverSwitch.Cli.exe inspect [--config profile.json] [--json]");
            Console.WriteLine("  SilverSwitch.Cli.exe switch --to official|bilibili [--config profile.json] [--launch]");
            Console.WriteLine("  SilverSwitch.Cli.exe rollback [--config profile.json] [--launch]");
            Console.WriteLine("  SilverSwitch.Cli.exe compare [--config profile.json] [--channel official|bilibili]");
            Console.WriteLine("  SilverSwitch.Cli.exe verify [--config profile.json]");
            Console.WriteLine();
            Console.WriteLine("不指定 --config 时使用 data/settings.json 与自动检测到的本机安装。");
        }

        private static void PrintStatus(RuntimeEnvironment env, GameStatus s)
        {
            Console.WriteLine("游戏目录：" + (env.GameDir ?? "(未检测到)"));
            Console.WriteLine("渠道：" + (s.CurrentChannelName ?? "未知") + " [" + (s.CurrentChannel ?? "?") + "]");
            if (!string.IsNullOrEmpty(s.ConfigError))
                Console.WriteLine("配置错误：" + s.ConfigError);
            Console.WriteLine("游戏配置存在：" + s.ConfigPresent);
            Console.WriteLine("官服启动器：" + env.OfficialLauncherDir + "（" + (s.OfficialLauncherInstalled ? "已找到" : "缺失") + "）");
            Console.WriteLine("B服启动器目录：" + env.BiliLauncherDir + "（" + (s.BiliLauncherInstalled ? "已安装" : "首次切换时部署") + "）");
            Console.WriteLine("官服快照：" + s.OfficialSnapshotFileCount + " 个文件，创建于 " + (s.OfficialSnapshotCreatedAt ?? "?"));
            Console.WriteLine("B服快照：" + s.BiliSnapshotFileCount + " 个文件，创建于 " + (s.BiliSnapshotCreatedAt ?? "?"));
            Console.WriteLine("游戏/启动器正在运行：" + s.IsGameRunning);
            foreach (RunningProcessInfo p in s.RunningProcesses)
                Console.WriteLine("  PID " + p.Id + " " + p.Name + " " + (p.Path ?? ""));
            if (s.LastSwitch != null)
                Console.WriteLine("上次切换：" + ChannelCatalog.DisplayName(s.LastSwitch.From) + " → "
                    + ChannelCatalog.DisplayName(s.LastSwitch.To) + " @ " + s.LastSwitch.At);
            if (s.Pending != null)
                Console.WriteLine("警告：检测到未完成的切换记录：" + s.Pending.From + " → " + s.Pending.To + " @ " + s.Pending.StartedAt);
        }
    }

    internal sealed class SimpleProgress : IProgress<SwitchProgress>
    {
        private string _lastStage;
        private int _lastReported = -100;

        public void Report(SwitchProgress value)
        {
            if (value == null)
                return;
            bool newStage = value.Stage != _lastStage;
            bool output = newStage || value.Percent >= _lastReported + 10 || value.Percent == 100;
            if (!output)
                return;
            _lastStage = value.Stage;
            _lastReported = value.Percent;
            StringBuilder line = new StringBuilder();
            line.Append('[').Append(value.Percent.ToString().PadLeft(3)).Append("%] ").Append(value.Stage);
            if (!string.IsNullOrEmpty(value.Detail))
                line.Append(" — ").Append(value.Detail);
            Console.WriteLine(line.ToString());
        }

        public void Finish()
        {
            Console.WriteLine();
        }
    }
}
