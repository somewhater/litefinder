using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace LiteFinder
{
    internal static class FileOps
    {
        private const uint CF_HDROP = 15;
        private const uint GMEM_MOVEABLE = 0x0002;
        private const uint GMEM_ZEROINIT = 0x0040;
        private const uint DROPEFFECT_COPY = 1;
        private const uint DROPEFFECT_MOVE = 2;
        private const uint DragQueryCount = 0xFFFFFFFF;

        // Discovered once; menu building happens on the UI thread.
        private static string _powerShell7;
        private static bool _powerShell7Searched;
        private static string _windowsTerminal;
        private static bool _windowsTerminalSearched;

        private const uint FO_MOVE = 0x0001;
        private const uint FO_COPY = 0x0002;
        private const uint FO_DELETE = 0x0003;

        private const ushort FOF_ALLOWUNDO = 0x0040;
        private const ushort FOF_NOCONFIRMMKDIR = 0x0200;
        private const ushort FOF_WANTNUKEWARNING = 0x4000;
        private const ushort FOF_NOCONFIRMATION = 0x0010;

        [StructLayout(LayoutKind.Sequential)]
        private struct DROPFILES
        {
            public uint pFiles;
            public int ptX;
            public int ptY;
            public int fNC;
            public int fWide;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEOPSTRUCT
        {
            public IntPtr hwnd;
            public uint wFunc;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string pFrom;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string pTo;
            public ushort fFlags;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fAnyOperationsAborted;
            public IntPtr hNameMappings;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string lpszProgressTitle;
        }

        [DllImport("user32.dll")]
        private static extern bool OpenClipboard(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern bool CloseClipboard();

        [DllImport("user32.dll")]
        private static extern bool EmptyClipboard();

        [DllImport("user32.dll")]
        private static extern IntPtr GetClipboardData(uint format);

        [DllImport("user32.dll")]
        private static extern IntPtr SetClipboardData(uint format, IntPtr memory);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterClipboardFormat(string format);

        [DllImport("user32.dll")]
        private static extern bool IsClipboardFormatAvailable(uint format);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern uint DragQueryFile(IntPtr hDrop, uint fileIndex, StringBuilder fileName, uint maxChars);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHFileOperation(ref SHFILEOPSTRUCT operation);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GlobalLock(IntPtr memory);

        [DllImport("kernel32.dll")]
        private static extern bool GlobalUnlock(IntPtr memory);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GlobalFree(IntPtr memory);

        public static bool SetClipboardFiles(string[] paths, bool move)
        {
            if (paths == null || paths.Length == 0) return false;
            List<string> valid = new List<string>();
            foreach (string path in paths)
            {
                if (!string.IsNullOrEmpty(path)) valid.Add(path);
            }
            if (valid.Count == 0) return false;

            IntPtr dropMemory = IntPtr.Zero;
            IntPtr effectMemory = IntPtr.Zero;
            if (!OpenClipboardWithRetry()) return false;
            try
            {
                if (!EmptyClipboard()) return false;
                dropMemory = CreateDropMemory(valid);
                if (dropMemory == IntPtr.Zero) return false;
                if (SetClipboardData(CF_HDROP, dropMemory) == IntPtr.Zero)
                {
                    GlobalFree(dropMemory);
                    return false;
                }
                dropMemory = IntPtr.Zero;

                effectMemory = GlobalAlloc(GMEM_MOVEABLE | GMEM_ZEROINIT, new UIntPtr(4));
                if (effectMemory != IntPtr.Zero)
                {
                    IntPtr pointer = GlobalLock(effectMemory);
                    if (pointer != IntPtr.Zero)
                    {
                        Marshal.WriteInt32(pointer, (int)(move ? DROPEFFECT_MOVE : DROPEFFECT_COPY));
                        GlobalUnlock(effectMemory);
                    }
                    uint format = RegisterClipboardFormat("Preferred DropEffect");
                    if (SetClipboardData(format, effectMemory) == IntPtr.Zero)
                    {
                        GlobalFree(effectMemory);
                        effectMemory = IntPtr.Zero;
                    }
                }
                return true;
            }
            finally
            {
                if (dropMemory != IntPtr.Zero) GlobalFree(dropMemory);
                if (effectMemory != IntPtr.Zero) GlobalFree(effectMemory);
                CloseClipboard();
            }
        }

        private static IntPtr CreateDropMemory(List<string> paths)
        {
            int byteCount = Marshal.SizeOf(typeof(DROPFILES)) + 2;
            foreach (string path in paths)
            {
                byteCount += (path.Length + 1) * 2;
            }

            IntPtr memory = GlobalAlloc(GMEM_MOVEABLE | GMEM_ZEROINIT, new UIntPtr((uint)byteCount));
            if (memory == IntPtr.Zero) return IntPtr.Zero;

            IntPtr pointer = GlobalLock(memory);
            if (pointer == IntPtr.Zero)
            {
                GlobalFree(memory);
                return IntPtr.Zero;
            }

            try
            {
                DROPFILES header = new DROPFILES();
                header.pFiles = (uint)Marshal.SizeOf(typeof(DROPFILES));
                header.fWide = 1;
                Marshal.StructureToPtr(header, pointer, false);

                IntPtr cursor = new IntPtr(pointer.ToInt64() + Marshal.SizeOf(typeof(DROPFILES)));
                foreach (string path in paths)
                {
                    byte[] bytes = Encoding.Unicode.GetBytes(path);
                    Marshal.Copy(bytes, 0, cursor, bytes.Length);
                    cursor = new IntPtr(cursor.ToInt64() + bytes.Length);
                    Marshal.WriteInt16(cursor, 0);
                    cursor = new IntPtr(cursor.ToInt64() + 2);
                }
                Marshal.WriteInt16(cursor, 0);
                return memory;
            }
            finally
            {
                GlobalUnlock(memory);
            }
        }

        public static string[] GetClipboardFiles(out bool move)
        {
            move = false;
            if (!IsClipboardFormatAvailable(CF_HDROP)) return new string[0];
            if (!OpenClipboardWithRetry()) return new string[0];
            try
            {
                IntPtr handle = GetClipboardData(CF_HDROP);
                if (handle == IntPtr.Zero) return new string[0];
                uint count = DragQueryFile(handle, DragQueryCount, null, 0);
                List<string> paths = new List<string>();
                for (uint i = 0; i < count; i++)
                {
                    uint length = DragQueryFile(handle, i, null, 0);
                    if (length == 0) continue;
                    StringBuilder builder = new StringBuilder((int)length + 1);
                    DragQueryFile(handle, i, builder, (uint)builder.Capacity);
                    if (builder.Length > 0) paths.Add(builder.ToString());
                }
                move = (ReadDropEffect() & DROPEFFECT_MOVE) != 0;
                return paths.ToArray();
            }
            finally
            {
                CloseClipboard();
            }
        }

        public static bool ClipboardHasFiles()
        {
            return IsClipboardFormatAvailable(CF_HDROP);
        }

        public static void ClearClipboardFiles()
        {
            if (!IsClipboardFormatAvailable(CF_HDROP)) return;
            if (!OpenClipboardWithRetry()) return;
            try
            {
                EmptyClipboard();
            }
            finally
            {
                CloseClipboard();
            }
        }

        private static uint ReadDropEffect()
        {
            uint format = RegisterClipboardFormat("Preferred DropEffect");
            IntPtr handle = GetClipboardData(format);
            if (handle == IntPtr.Zero) return DROPEFFECT_COPY;
            IntPtr pointer = GlobalLock(handle);
            if (pointer == IntPtr.Zero) return DROPEFFECT_COPY;
            try
            {
                return (uint)Marshal.ReadInt32(pointer);
            }
            finally
            {
                GlobalUnlock(handle);
            }
        }

        private static bool OpenClipboardWithRetry()
        {
            for (int attempt = 0; attempt < 6; attempt++)
            {
                if (OpenClipboard(IntPtr.Zero)) return true;
                Thread.Sleep(30);
            }
            return false;
        }

        public static bool CopyOrMove(string[] paths, string destination, bool move, IntPtr owner)
        {
            if (paths == null || paths.Length == 0 || string.IsNullOrEmpty(destination)) return false;
            try
            {
                SHFILEOPSTRUCT operation = new SHFILEOPSTRUCT();
                operation.hwnd = owner;
                operation.wFunc = move ? FO_MOVE : FO_COPY;
                operation.pFrom = BuildSourceList(paths);
                operation.pTo = destination + "\0";
                operation.fFlags = FOF_NOCONFIRMMKDIR;
                if (move) operation.fFlags |= FOF_ALLOWUNDO;
                int result = SHFileOperation(ref operation);
                return result == 0 && !operation.fAnyOperationsAborted;
            }
            catch
            {
                return false;
            }
        }

        public static bool DeleteFiles(string[] paths, IntPtr owner, bool showConfirmation)
        {
            if (paths == null || paths.Length == 0) return false;
            try
            {
                SHFILEOPSTRUCT operation = new SHFILEOPSTRUCT();
                operation.hwnd = owner;
                operation.wFunc = FO_DELETE;
                operation.pFrom = BuildSourceList(paths);
                operation.fFlags = (ushort)(FOF_ALLOWUNDO | FOF_WANTNUKEWARNING);
                if (!showConfirmation) operation.fFlags |= FOF_NOCONFIRMATION;
                int result = SHFileOperation(ref operation);
                return result == 0 && !operation.fAnyOperationsAborted;
            }
            catch
            {
                return false;
            }
        }

        public static string CreateFolder(string parent)
        {
            try
            {
                if (string.IsNullOrEmpty(parent) || !Directory.Exists(parent)) return null;
                string baseName = L.T("New Folder", "新建文件夹");
                string candidate = Path.Combine(parent, baseName);
                int suffix = 2;
                while (Directory.Exists(candidate) || File.Exists(candidate))
                {
                    candidate = Path.Combine(parent, baseName + " (" + suffix + ")");
                    suffix++;
                }
                Directory.CreateDirectory(candidate);
                return candidate;
            }
            catch
            {
                return null;
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHELLEXECUTEINFO
        {
            public int cbSize;
            public uint fMask;
            public IntPtr hwnd;
            public string lpVerb;
            public string lpFile;
            public string lpParameters;
            public string lpDirectory;
            public int nShow;
            public IntPtr hInstApp;
            public IntPtr lpIDList;
            public string lpClass;
            public IntPtr hkeyClass;
            public uint dwHotKey;
            public IntPtr hIconOrMonitor;
            public IntPtr hProcess;
        }

        private const uint SeeMaskInvokeIdList = 0x0000000C;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool ShellExecuteEx(ref SHELLEXECUTEINFO info);

        public static void ShowProperties(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            // Process.Start with the "properties" verb does nothing: the shell
            // only honours that verb with SEE_MASK_INVOKEIDLIST. The sheet is
            // shown by the calling thread and blocks until it is closed, so it
            // runs on its own thread to keep the window responsive.
            Thread thread = new Thread(new ThreadStart(delegate
            {
                try
                {
                    SHELLEXECUTEINFO info = new SHELLEXECUTEINFO();
                    info.cbSize = Marshal.SizeOf(typeof(SHELLEXECUTEINFO));
                    info.fMask = SeeMaskInvokeIdList;
                    info.lpVerb = "properties";
                    info.lpFile = path;
                    info.nShow = 5;
                    ShellExecuteEx(ref info);
                }
                catch
                {
                }
            }));
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
        }

        private static string WindowsPowerShellPath()
        {
            string systemRoot = Environment.GetEnvironmentVariable("SystemRoot");
            string fileName = string.IsNullOrEmpty(systemRoot)
                ? "powershell.exe"
                : Path.Combine(systemRoot, "System32", "WindowsPowerShell", "v1.0", "powershell.exe");
            if (!File.Exists(fileName)) fileName = "powershell.exe";
            return fileName;
        }

        public static void OpenPowerShell(string path)
        {
            try
            {
                // Only cheap, local existence checks may run on the UI thread.
                if (string.IsNullOrEmpty(path) || (!Paths.IsSlowProbe(path) && !Directory.Exists(path))) return;
                ProcessStartInfo info = new ProcessStartInfo(WindowsPowerShellPath());
                info.WorkingDirectory = path;
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch
            {
            }
        }

        private static string FirstExisting(string[] candidates)
        {
            foreach (string candidate in candidates)
            {
                try
                {
                    if (File.Exists(candidate)) return candidate;
                }
                catch
                {
                }
            }
            return null;
        }

        private static string FindOnPath(string fileName)
        {
            try
            {
                string pathVariable = Environment.GetEnvironmentVariable("Path");
                if (string.IsNullOrEmpty(pathVariable)) return null;
                foreach (string raw in pathVariable.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string directory = raw.Trim().Trim('"');
                    if (directory.Length == 0) continue;
                    try
                    {
                        string candidate = Path.Combine(Environment.ExpandEnvironmentVariables(directory), fileName);
                        if (File.Exists(candidate)) return candidate;
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        public static string FindPowerShell7()
        {
            if (!_powerShell7Searched)
            {
                _powerShell7Searched = true;
                string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                _powerShell7 = FirstExisting(new string[]
                {
                    Path.Combine(programFiles, "PowerShell", "7", "pwsh.exe"),
                    Path.Combine(programFiles, "PowerShell", "7-preview", "pwsh.exe"),
                    Path.Combine(localAppData, "Microsoft", "WindowsApps", "pwsh.exe")
                }) ?? FindOnPath("pwsh.exe");
            }
            return _powerShell7;
        }

        public static string FindWindowsTerminal()
        {
            if (!_windowsTerminalSearched)
            {
                _windowsTerminalSearched = true;
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                _windowsTerminal = FirstExisting(new string[]
                {
                    Path.Combine(localAppData, "Microsoft", "WindowsApps", "wt.exe")
                }) ?? FindOnPath("wt.exe");
            }
            return _windowsTerminal;
        }

        public static bool TerminalAvailable
        {
            get { return FindWindowsTerminal() != null || FindPowerShell7() != null; }
        }

        private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int maxCount);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inheritHandle, uint processId);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool GetTokenInformation(IntPtr token, int informationClass,
            IntPtr information, int length, out int returnedLength);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern IntPtr GetSidSubAuthority(IntPtr sid, uint index);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern IntPtr GetSidSubAuthorityCount(IntPtr sid);

        // Integrity level of a process token: 0x1000 Low, 0x2000 Medium,
        // 0x3000 High, or -1 when the token cannot be read.
        private static int TokenIntegrity(uint processId)
        {
            IntPtr process = OpenProcess(0x1000, false, processId);
            if (process == IntPtr.Zero) return -1;
            try
            {
                IntPtr token;
                if (!OpenProcessToken(process, 0x0008, out token)) return -1;
                try
                {
                    int size = 0;
                    GetTokenInformation(token, 25, IntPtr.Zero, 0, out size);
                    if (size <= 0) return -1;
                    IntPtr buffer = Marshal.AllocHGlobal(size);
                    try
                    {
                        int returned;
                        if (!GetTokenInformation(token, 25, buffer, size, out returned)) return -1;
                        IntPtr sid = Marshal.ReadIntPtr(buffer);
                        byte count = Marshal.ReadByte(GetSidSubAuthorityCount(sid));
                        if (count == 0) return -1;
                        return Marshal.ReadInt32(GetSidSubAuthority(sid, (uint)(count - 1)));
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(buffer);
                    }
                }
                finally
                {
                    CloseHandle(token);
                }
            }
            finally
            {
                CloseHandle(process);
            }
        }

        // Windows Terminal keeps separate instances for elevated and normal
        // windows. A process with a lower integrity level asking a higher one
        // to open a window gets no window at all ("wt.exe" starts and exits
        // silently), so that case is detected up front. Note the token's
        // Administrators group is not a reliable signal here: a process started
        // from an elevated parent keeps that group even at Medium integrity.
        private static bool HasHigherIntegrityWindowsTerminal()
        {
            try
            {
                int self = TokenIntegrity((uint)Process.GetCurrentProcess().Id);
                if (self <= 0) return false;
                bool found = false;
                EnumWindows(delegate(IntPtr hwnd, IntPtr lParam)
                {
                    StringBuilder name = new StringBuilder(64);
                    GetClassName(hwnd, name, name.Capacity);
                    if (name.ToString() != "CASCADIA_HOSTING_WINDOW_CLASS") return true;
                    uint processId;
                    GetWindowThreadProcessId(hwnd, out processId);
                    if (processId == 0) return true;
                    int integrity = TokenIntegrity(processId);
                    if (integrity > self)
                    {
                        found = true;
                        return false;
                    }
                    return true;
                }, IntPtr.Zero);
                return found;
            }
            catch
            {
                return false;
            }
        }

        // Opens the modern terminal: Windows Terminal when it is installed,
        // running PowerShell 7 when available and Windows PowerShell otherwise.
        // When Windows Terminal cannot take a window (it is running elevated
        // but this process is not), or it is not installed at all, the shell
        // opens in its own console window. The menu item is only offered when
        // either Windows Terminal or PowerShell 7 is present.
        public static void OpenTerminal(string path)
        {
            try
            {
                // Only cheap, local existence checks may run on the UI thread.
                if (string.IsNullOrEmpty(path) || (!Paths.IsSlowProbe(path) && !Directory.Exists(path))) return;
                string shell = FindPowerShell7();
                bool isPowerShell7 = shell != null;
                if (shell == null) shell = WindowsPowerShellPath();

                // A trailing backslash would escape the closing quote in the
                // terminal's command line; "C:\." addresses a drive root safely.
                string directory = path.EndsWith("\\", StringComparison.Ordinal) ? path + "." : path;

                // Shells name their window after their own executable, which
                // makes it hard to tell which version opened. Name it instead.
                int major = 7;
                if (isPowerShell7)
                {
                    try { major = FileVersionInfo.GetVersionInfo(shell).FileMajorPart; } catch { }
                }
                string title = isPowerShell7 ? "PowerShell " + major : "Windows PowerShell 5.1";
                string setTitle = "$Host.UI.RawUI.WindowTitle = '" + title.Replace("'", "''") + "'";
                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(setTitle));

                ProcessStartInfo info;
                string terminal = FindWindowsTerminal();
                bool canUseTerminal = terminal != null && !HasHigherIntegrityWindowsTerminal();
                if (canUseTerminal)
                {
                    info = new ProcessStartInfo(terminal);
                    info.Arguments = "-d \"" + directory + "\" --title \"" + title + "\" \"" + shell +
                        "\" -NoLogo -NoExit -EncodedCommand " + encoded;
                }
                else
                {
                    info = new ProcessStartInfo(shell);
                    info.Arguments = "-NoLogo -NoExit -EncodedCommand " + encoded;
                }
                info.WorkingDirectory = path;
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch
            {
            }
        }

        public static void OpenWith(string path)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo("rundll32.exe",
                    "shell32.dll,OpenAs_RunDLL \"" + path + "\"");
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch
            {
            }
        }

        private static string BuildSourceList(string[] paths)
        {
            return string.Join("\0", paths) + "\0";
        }
    }
}