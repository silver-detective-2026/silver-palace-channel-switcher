using System;
using System.Collections.Generic;

namespace SilverSwitch.Core
{
    public class SwitchException : Exception
    {
        public SwitchException(string message) : base(message) { }
        public SwitchException(string message, Exception inner) : base(message, inner) { }
    }

    public class FileEntry
    {
        public string Path { get; set; }
        public long Size { get; set; }
        public string Sha256 { get; set; }
    }

    public class ChannelManifest
    {
        public int SchemaVersion { get; set; }
        public string Channel { get; set; }
        public string DisplayName { get; set; }
        public string Note { get; set; }
        public string CreatedAt { get; set; }
        public long TotalBytes { get; set; }
        public List<FileEntry> Files { get; set; }
    }

    public class SwitchProgress
    {
        public string Stage { get; set; }
        public string Detail { get; set; }
        public int Percent { get; set; }
    }

    public class SwitchOperationResult
    {
        public bool Changed { get; set; }
        public string From { get; set; }
        public string To { get; set; }
        public int FilesWritten { get; set; }
        public int FilesRemoved { get; set; }
        public string Message { get; set; }
        public string SnapshotBackupPath { get; set; }
    }

    public class LastSwitchRecord
    {
        public string From { get; set; }
        public string To { get; set; }
        public string At { get; set; }
    }

    public class PendingSwitchRecord
    {
        public string From { get; set; }
        public string To { get; set; }
        public string StartedAt { get; set; }
    }

    public class RunningProcessInfo
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Path { get; set; }
    }

    public class GameStatus
    {
        public string GameDir { get; set; }
        public bool GameDirExists { get; set; }
        public bool GameFilesPresent { get; set; }
        public bool ConfigPresent { get; set; }
        public string CurrentChannel { get; set; }
        public string CurrentChannelName { get; set; }
        public string ConfigError { get; set; }
        public bool BiliLauncherInstalled { get; set; }
        public bool OfficialLauncherInstalled { get; set; }
        public bool IsGameRunning { get; set; }
        public List<RunningProcessInfo> RunningProcesses { get; set; }
        public LastSwitchRecord LastSwitch { get; set; }
        public PendingSwitchRecord Pending { get; set; }
        public string OfficialSnapshotCreatedAt { get; set; }
        public string BiliSnapshotCreatedAt { get; set; }
        public int OfficialSnapshotFileCount { get; set; }
        public int BiliSnapshotFileCount { get; set; }
    }

    public class ChannelCompareResult
    {
        public string Channel { get; set; }
        public int Total { get; set; }
        public int Matching { get; set; }
        public int Missing { get; set; }
        public int Different { get; set; }
        public List<string> Examples { get; set; }
    }

    public class LaunchResult
    {
        public bool Started { get; set; }
        public string LauncherPath { get; set; }
        public string Message { get; set; }
    }
}
