using System;
using System.IO;
using System.Text;

namespace SilverSwitch.Core
{
    public static class PathUtil
    {
        public static string TrimTrailingSeparator(string path)
        {
            if (string.IsNullOrEmpty(path))
                return path;
            string full = Path.GetFullPath(path);
            string root = Path.GetPathRoot(full);
            if (!string.IsNullOrEmpty(root) && string.Equals(full, root, StringComparison.OrdinalIgnoreCase))
                return full;
            return full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        public static string NormalizeRelative(string relative)
        {
            if (string.IsNullOrWhiteSpace(relative))
                throw new SwitchException("快照清单中存在空路径。");
            string n = relative.Replace('\\', '/').Trim();
            if (n.StartsWith("./", StringComparison.Ordinal))
                n = n.Substring(2);
            n = n.TrimStart('/');
            if (n.Length == 0 || Path.IsPathRooted(n) || n.IndexOf(':') >= 0)
                throw new SwitchException("快照清单中存在不安全的路径：" + relative);
            string[] parts = n.Split('/');
            foreach (string part in parts)
            {
                if (part.Length == 0 || part == "." || part == "..")
                    throw new SwitchException("快照清单中存在不安全的路径：" + relative);
            }
            return string.Join("/", parts);
        }

        public static string CombineUnderRoot(string root, string relative)
        {
            string rel = NormalizeRelative(relative);
            string rootFull = TrimTrailingSeparator(root);
            string full = Path.GetFullPath(Path.Combine(rootFull, rel.Replace('/', Path.DirectorySeparatorChar)));
            string prefix = rootFull + Path.DirectorySeparatorChar;
            if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                throw new SwitchException("路径越过了允许的根目录：" + relative);
            return full;
        }

        public static bool PathEquals(string a, string b)
        {
            if (a == null || b == null)
                return false;
            try
            {
                return string.Equals(TrimTrailingSeparator(a), TrimTrailingSeparator(b), StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return string.Equals(a.TrimEnd('\\', '/'), b.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
            }
        }

        public static void WriteUtf8NoBom(string path, string text)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }

        public static void WriteTextAtomic(string path, string text)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            string tmp = path + ".silverswitch.tmp";
            File.WriteAllText(tmp, text, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                try
                {
                    File.Replace(tmp, path, null, true);
                }
                catch
                {
                    File.Copy(tmp, path, true);
                    File.Delete(tmp);
                }
            }
            else
            {
                File.Move(tmp, path);
            }
        }

        public static void DeleteFileIfExists(string path)
        {
            if (!File.Exists(path))
                return;
            try
            {
                File.SetAttributes(path, FileAttributes.Normal);
            }
            catch
            {
            }
            File.Delete(path);
        }

        public static string RelativeWithSlashes(string root, string fullPath)
        {
            string rootFull = TrimTrailingSeparator(root);
            string full = Path.GetFullPath(fullPath);
            string prefix = rootFull + Path.DirectorySeparatorChar;
            if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                throw new SwitchException("文件不在预期目录内：" + fullPath);
            return full.Substring(prefix.Length).Replace('\\', '/');
        }
    }
}
