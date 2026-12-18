using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LiteFinder
{
    public sealed class WorkspaceState
    {
        public string Path { get; set; }
    }

    public sealed class AppState
    {
        public List<WorkspaceState> Workspaces { get; set; }
        public string ActivePath { get; set; }
        public string SortColumn { get; set; }
        public bool SortAscending { get; set; }
        public int WinX { get; set; }
        public int WinY { get; set; }
        public int WinW { get; set; }
        public int WinH { get; set; }
        public bool Maximized { get; set; }
        public bool AutoStart { get; set; }
        public bool ShowHidden { get; set; }
        public bool FirstRun { get; set; }
        public string Language { get; set; }

        public AppState()
        {
            Workspaces = new List<WorkspaceState>();
            ActivePath = string.Empty;
            SortColumn = "name";
            SortAscending = true;
            WinX = int.MinValue;
            WinY = int.MinValue;
            WinW = 0;
            WinH = 0;
            AutoStart = true;
            FirstRun = true;
            Language = "en";
        }
    }

    public static class Store
    {
        private const string AppFolderName = "LiteFinder";
        private const string ConfigFileName = "config.json";
        private const string LegacyFileName = "litefinder.json";
        private const string DataDirOverride = "LITEFINDER_DATA_DIR";

        private static string _path;
        private static string _resolved;
        private static string _legacyPath;
        private static bool _legacyChecked;

        public static string ConfigPath
        {
            get
            {
                if (_path == null) Resolve();
                return _path;
            }
        }

        public static string LocationKind
        {
            get
            {
                if (_resolved == null) Resolve();
                return _resolved;
            }
        }

        private static void Resolve()
        {
            try
            {
                string overrideDir = Environment.GetEnvironmentVariable(DataDirOverride);
                if (!string.IsNullOrWhiteSpace(overrideDir))
                {
                    Directory.CreateDirectory(overrideDir);
                    _path = Path.Combine(overrideDir, ConfigFileName);
                    _resolved = "custom";
                    HidePath(overrideDir);
                    return;
                }
            }
            catch
            {
            }

            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppFolderName);
                Directory.CreateDirectory(dir);
                _path = Path.Combine(dir, ConfigFileName);
                _resolved = "user";
                HidePath(dir);
                return;
            }
            catch
            {
            }

            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppFolderName);
                Directory.CreateDirectory(dir);
                _path = Path.Combine(dir, ConfigFileName);
                _resolved = "roaming";
                HidePath(dir);
                return;
            }
            catch
            {
            }

            try
            {
                string dir = Path.Combine(Path.GetTempPath(), AppFolderName);
                Directory.CreateDirectory(dir);
                _path = Path.Combine(dir, ConfigFileName);
                _resolved = "temp";
            }
            catch
            {
                _path = Path.Combine(Path.GetTempPath(), "LiteFinder-config.json");
                _resolved = "temp";
            }
        }

        private static string LegacyPath
        {
            get
            {
                if (_legacyChecked) return _legacyPath;
                _legacyChecked = true;
                try
                {
                    string dir = Path.GetDirectoryName(Application.ExecutablePath);
                    if (!string.IsNullOrEmpty(dir)) _legacyPath = Path.Combine(dir, LegacyFileName);
                }
                catch
                {
                }
                return _legacyPath;
            }
        }

        public static AppState Load()
        {
            AppState state = TryRead(ConfigPath);
            if (state != null) return state;

            string legacy = LegacyPath;
            if (!string.IsNullOrEmpty(legacy) &&
                !string.Equals(legacy, ConfigPath, StringComparison.OrdinalIgnoreCase) &&
                File.Exists(legacy))
            {
                AppState migrated = TryRead(legacy);
                if (migrated != null)
                {
                    if (Save(migrated))
                    {
                        try
                        {
                            File.SetAttributes(legacy, FileAttributes.Normal);
                            File.Delete(legacy);
                        }
                        catch
                        {
                            HidePath(legacy);
                        }
                    }
                    return migrated;
                }
            }
            return new AppState();
        }

        private static AppState TryRead(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return null;
                AppState state = new JavaScriptSerializer().Deserialize<AppState>(json);
                if (state == null) return null;
                if (state.Workspaces == null) state.Workspaces = new List<WorkspaceState>();
                if (state.SortColumn == null) state.SortColumn = "name";
                return state;
            }
            catch
            {
                return null;
            }
        }

        public static bool Save(AppState state)
        {
            try
            {
                string json = new JavaScriptSerializer().Serialize(state);
                string target = ConfigPath;
                string dir = Path.GetDirectoryName(target);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                    HidePath(dir);
                }
                string temp = target + ".tmp";
                File.WriteAllText(temp, json, new UTF8Encoding(false));
                if (File.Exists(target))
                {
                    File.SetAttributes(target, FileAttributes.Normal);
                    try
                    {
                        File.Replace(temp, target, null);
                    }
                    catch
                    {
                        File.Copy(temp, target, true);
                        File.Delete(temp);
                    }
                }
                else
                {
                    File.Move(temp, target);
                }
                HidePath(target);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void HidePath(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return;
                FileAttributes attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.Hidden) == FileAttributes.Hidden) return;
                File.SetAttributes(path, attributes | FileAttributes.Hidden);
            }
            catch
            {
            }
        }
    }

    public static class AutoStart
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "LiteFinder";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    string value = key.GetValue(RunValueName) as string;
                    return !string.IsNullOrEmpty(value);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool Enable()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (key == null) return false;
                    key.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\" --tray", RegistryValueKind.String);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool Disable()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return true;
                    key.DeleteValue(RunValueName, false);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }

    public static class Paths
    {
        public static string Normalize(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            path = path.Trim().Trim('"');
            try
            {
                string full = Path.GetFullPath(path);
                string root = Path.GetPathRoot(full);
                if (!string.IsNullOrEmpty(root) && string.Equals(full, root, StringComparison.OrdinalIgnoreCase))
                {
                    return root;
                }
                return full.TrimEnd('\\', '/');
            }
            catch
            {
                return null;
            }
        }

        public static string DisplayName(string path)
        {
            if (string.IsNullOrEmpty(path)) return string.Empty;
            string root = Path.GetPathRoot(path);
            if (!string.IsNullOrEmpty(root) && string.Equals(path.TrimEnd('\\'), root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            {
                return root.Substring(0, Math.Min(2, root.Length));
            }
            try
            {
                string name = Path.GetFileName(path.TrimEnd('\\', '/'));
                return string.IsNullOrEmpty(name) ? path : name;
            }
            catch
            {
                return path;
            }
        }

        // True for locations whose existence check may block for a long time
        // when they are unreachable: UNC shares and mapped or unknown drives.
        public static bool IsSlowProbe(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            try
            {
                string root = Path.GetPathRoot(path);
                if (string.IsNullOrEmpty(root)) return false;
                if (root.StartsWith(@"\\", StringComparison.Ordinal) ||
                    root.StartsWith("//", StringComparison.Ordinal))
                {
                    return true;
                }
                DriveType type = new DriveInfo(root).DriveType;
                return type == DriveType.Network || type == DriveType.Unknown ||
                       type == DriveType.NoRootDirectory;
            }
            catch
            {
                return false;
            }
        }

        public static bool Contains(string parent, string child)
        {
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(child)) return false;
            if (string.Equals(parent, child, StringComparison.OrdinalIgnoreCase)) return true;
            string prefix = parent.EndsWith("\\") ? parent : parent + "\\";
            return child.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static class Format
    {
        public static string Size(long bytes)
        {
            if (bytes < 0) return string.Empty;
            if (bytes < 1024) return bytes.ToString() + " B";
            double value = bytes;
            string[] units = new string[] { "KB", "MB", "GB", "TB" };
            int unit = 0;
            value = value / 1024.0;
            while (value >= 1024.0 && unit < units.Length - 1)
            {
                value = value / 1024.0;
                unit++;
            }
            string text = value >= 100 ? value.ToString("0") : value.ToString("0.#");
            return text + " " + units[unit];
        }

        public static string Date(DateTime value)
        {
            DateTime now = DateTime.Now;
            DateTime today = now.Date;
            if (L.Chinese)
            {
                if (value.Date == today) return "今天 " + value.ToString("HH:mm");
                if (value.Date == today.AddDays(-1)) return "昨天 " + value.ToString("HH:mm");
                if (value.Year == now.Year) return value.ToString("M月d日 HH:mm");
                return value.ToString("yyyy/M/d");
            }
            // English output must not follow the OS locale (zh-CN would print "12月 4").
            string time = value.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (value.Date == today) return "Today " + time;
            if (value.Date == today.AddDays(-1)) return "Yesterday " + time;
            if (value.Year == now.Year) return value.ToString("MMM d", CultureInfo.InvariantCulture) + " " + time;
            return value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        }
    }
}