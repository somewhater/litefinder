using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace LiteFinder
{
    internal static partial class Native
    {
        public const int WM_NCLBUTTONDOWN = 0x00A1;
        public const int WM_NCHITTEST = 0x0084;
        public const int WM_NCLBUTTONDBLCLK = 0x00A3;

        public const int HTCAPTION = 2;
        public const int HTLEFT = 10;
        public const int HTRIGHT = 11;
        public const int HTTOP = 12;
        public const int HTTOPLEFT = 13;
        public const int HTTOPRIGHT = 14;
        public const int HTBOTTOM = 15;
        public const int HTBOTTOMLEFT = 16;
        public const int HTBOTTOMRIGHT = 17;

        public const int SW_SHOW = 5;
        public const int SW_RESTORE = 9;

        public const int WM_GETMINMAXINFO = 0x0024;
        public const int WM_DISPLAYCHANGE = 0x007E;
        public const uint MonitorDefaultToNearest = 1;
        private const uint SwpNoMove = 0x0002;
        public const uint SwpNoSize = 0x0001;
        private const uint SwpShowWindow = 0x0040;
        public const uint SwpNoZOrder = 0x0004;
        public const uint SwpNoActivate = 0x0010;

        public static readonly IntPtr HwndTopmost = new IntPtr(-1);
        public static readonly IntPtr HwndNotTopmost = new IntPtr(-2);

        public const uint SHGFI_ICON = 0x000000100;
        public const uint SHGFI_LARGEICON = 0x000000000;
        public const uint SHGFI_SMALLICON = 0x000000001;
        public const uint SHGFI_USEFILEATTRIBUTES = 0x000000010;
        public const uint SHGFI_TYPENAME = 0x000000400;
        public const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;

        private const uint SIGDN_FILESYSPATH = 0x80058000;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;

            public POINT(int x, int y)
            {
                X = x;
                Y = y;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public class MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        public sealed class TrayPlacement
        {
            public Rectangle Monitor;
            public Rectangle WorkArea;
            public Rectangle TrayRect;
            public bool Horizontal;
            public float Scale = 1f;
        }

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessage(string message);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxCount);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        public static readonly uint RestoreMessage = RegisterWindowMessage("LiteFinder.Restore.Window");

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool AllowSetForegroundWindow(int processId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        public static extern bool AttachThreadInput(uint attach, uint attachTo, bool attachFlag);

        [DllImport("user32.dll")]
        public static extern void SwitchToThisWindow(IntPtr hWnd, bool altTab);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter,
            int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll")]
        private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint colorKey, byte alpha, uint flags);

        public static void MakeOpaque(IntPtr hwnd)
        {
            try
            {
                SetLayeredWindowAttributes(hwnd, 0, 255, 0x00000002);
            }
            catch
            {
            }
        }

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(POINT point, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string className, string windowTitle);

        [DllImport("user32.dll")]
        private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clipRect, MonitorEnumProc callback, IntPtr data);

        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);

        private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr dc, ref RECT monitorRect, IntPtr data);

        public static Rectangle ToRectangle(RECT rect)
        {
            return Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        }

        public static bool TryGetMonitorInfo(IntPtr monitor, out MONITORINFO info)
        {
            info = new MONITORINFO();
            info.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            return monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info);
        }

        public static Rectangle GetWindowRectangle(IntPtr hwnd)
        {
            RECT rect;
            if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out rect)) return Rectangle.Empty;
            return ToRectangle(rect);
        }

        public static Rectangle WorkAreaAtPoint(int x, int y)
        {
            MONITORINFO info;
            if (TryGetMonitorInfo(MonitorFromPoint(new POINT(x, y), MonitorDefaultToNearest), out info))
            {
                return ToRectangle(info.rcWork);
            }
            return new Rectangle(0, 0, 1920, 1040);
        }

        public static Rectangle PrimaryWorkArea()
        {
            return WorkAreaAtPoint(0, 0);
        }

        // Returns the work area of the first monitor on which at least
        // minVisible x minVisible pixels of rect are displayed, or null when
        // the rectangle is effectively off-screen.
        public static Rectangle? FindWorkAreaForRect(Rectangle rect, int minVisible)
        {
            Rectangle? found = null;
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr monitor, IntPtr dc, ref RECT monitorRect, IntPtr data)
            {
                MONITORINFO info;
                if (!TryGetMonitorInfo(monitor, out info)) return true;
                Rectangle work = ToRectangle(info.rcWork);
                Rectangle intersection = Rectangle.Intersect(work, rect);
                if (intersection.Width >= minVisible && intersection.Height >= minVisible)
                {
                    found = work;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        public static bool IsRectVisible(Rectangle rect, int minVisible)
        {
            return FindWorkAreaForRect(rect, minVisible).HasValue;
        }

        // Locates the notification area of the main taskbar in physical
        // pixels together with the work area of the monitor that hosts it.
        public static TrayPlacement GetTrayPlacement()
        {
            TrayPlacement placement = new TrayPlacement();
            placement.Monitor = new Rectangle(0, 0, 1920, 1080);
            placement.WorkArea = new Rectangle(0, 0, 1920, 1040);
            placement.TrayRect = Rectangle.Empty;

            IntPtr tray = FindWindow("Shell_TrayWnd", null);
            IntPtr anchor = tray;
            if (anchor != IntPtr.Zero)
            {
                IntPtr notify = FindWindowEx(anchor, IntPtr.Zero, "TrayNotifyWnd", null);
                if (notify != IntPtr.Zero) anchor = notify;
            }
            if (anchor == IntPtr.Zero)
            {
                anchor = FindWindow("Shell_SecondaryTrayWnd", null);
            }

            IntPtr monitor = MonitorFromPoint(new POINT(0, 0), MonitorDefaultToNearest);
            if (anchor != IntPtr.Zero)
            {
                placement.TrayRect = GetWindowRectangle(anchor);
                if (placement.TrayRect.Width > 0 && placement.TrayRect.Height > 0)
                {
                    monitor = MonitorFromWindow(anchor, MonitorDefaultToNearest);
                }
            }
            if (placement.TrayRect.Width <= 0 || placement.TrayRect.Height <= 0)
            {
                placement.TrayRect = Rectangle.Empty;
            }

            MONITORINFO info;
            if (TryGetMonitorInfo(monitor, out info))
            {
                placement.Monitor = ToRectangle(info.rcMonitor);
                placement.WorkArea = ToRectangle(info.rcWork);
                try
                {
                    uint dpiX;
                    uint dpiY;
                    if (GetDpiForMonitor(monitor, 0, out dpiX, out dpiY) == 0 && dpiX > 0)
                    {
                        placement.Scale = dpiX / 96f;
                    }
                }
                catch
                {
                }
            }

            if (placement.TrayRect.IsEmpty)
            {
                placement.TrayRect = new Rectangle(placement.WorkArea.Right - 400, placement.WorkArea.Bottom - 48, 400, 48);
            }
            placement.Horizontal = placement.TrayRect.Width >= placement.TrayRect.Height;
            return placement;
        }

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("shcore.dll")]
        private static extern int SetProcessDpiAwareness(int value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes,
            ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        public static void EnableDpiAwareness()
        {
            try
            {
                if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            }
            catch
            {
            }
            try
            {
                if (SetProcessDpiAwareness(2) == 0) return;
            }
            catch
            {
            }
            try
            {
                SetProcessDPIAware();
            }
            catch
            {
            }
        }

        public static void ShowExistingWindow()
        {
            IntPtr hwnd = FindMainWindow();
            if (hwnd == IntPtr.Zero) return;
            AllowSetForegroundWindow(-1);
            if (RestoreMessage != 0)
            {
                PostMessage(hwnd, (int)RestoreMessage, IntPtr.Zero, IntPtr.Zero);
            }
            if (IsIconic(hwnd)) ShowWindow(hwnd, SW_RESTORE);
            else ShowWindow(hwnd, SW_SHOW);
            ForceForeground(hwnd);
        }

        public static void ForceForeground(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            if (IsIconic(hwnd)) ShowWindow(hwnd, SW_RESTORE);
            else ShowWindow(hwnd, SW_SHOW);
            BringWindowToTop(hwnd);
            SetWindowPos(hwnd, HwndTopmost, 0, 0, 0, 0,
                SwpNoMove | SwpNoSize | SwpShowWindow);
            SetWindowPos(hwnd, HwndNotTopmost, 0, 0, 0, 0,
                SwpNoMove | SwpNoSize | SwpShowWindow);
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                SwpNoMove | SwpNoSize | SwpShowWindow);

            uint foregroundProcess;
            uint foregroundThread = GetWindowThreadProcessId(GetForegroundWindow(), out foregroundProcess);
            uint currentThread = GetCurrentThreadId();
            bool attached = false;
            if (foregroundThread != 0 && foregroundThread != currentThread)
            {
                attached = AttachThreadInput(currentThread, foregroundThread, true);
            }
            try
            {
                SetForegroundWindow(hwnd);
                SwitchToThisWindow(hwnd, true);
            }
            finally
            {
                if (attached) AttachThreadInput(currentThread, foregroundThread, false);
            }
        }

        private static IntPtr FindMainWindow()
        {
            IntPtr hwnd = FindWindow(null, FinderForm.WindowTitle);
            if (hwnd != IntPtr.Zero && IsMainWindow(hwnd)) return hwnd;

            IntPtr result = IntPtr.Zero;
            EnumWindows(delegate(IntPtr candidate, IntPtr lParam)
            {
                if (!IsMainWindow(candidate)) return true;
                result = candidate;
                return false;
            }, IntPtr.Zero);
            return result;
        }

        private static bool IsMainWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            StringBuilder title = new StringBuilder(256);
            GetWindowText(hwnd, title, title.Capacity);
            if (!string.Equals(title.ToString(), FinderForm.WindowTitle, StringComparison.Ordinal)) return false;
            StringBuilder className = new StringBuilder(256);
            GetClassName(hwnd, className, className.Capacity);
            return className.ToString().IndexOf("WindowsForms10.Window.20008",
                StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static Bitmap GetShellIcon(string path, bool large)
        {
            SHFILEINFO info = new SHFILEINFO();
            uint flags = SHGFI_ICON | (large ? SHGFI_LARGEICON : SHGFI_SMALLICON);
            IntPtr result = SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), flags);
            if (result == IntPtr.Zero || info.hIcon == IntPtr.Zero) return null;
            try
            {
                using (Icon icon = Icon.FromHandle(info.hIcon))
                {
                    int w = icon.Width;
                    int h = icon.Height;
                    if (w <= 0 || h <= 0) return null;
                    Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.DrawIcon(icon, new Rectangle(0, 0, w, h));
                    }
                    return bmp;
                }
            }
            catch
            {
                return null;
            }
            finally
            {
                DestroyIcon(info.hIcon);
            }
        }

        public static string GetShellTypeName(string path)
        {
            SHFILEINFO info = new SHFILEINFO();
            SHGetFileInfo(path, FILE_ATTRIBUTE_NORMAL, ref info,
                (uint)Marshal.SizeOf(typeof(SHFILEINFO)), SHGFI_TYPENAME | SHGFI_USEFILEATTRIBUTES);
            if (!string.IsNullOrEmpty(info.szTypeName)) return info.szTypeName;
            return L.T("File", "文件");
        }

        public static string[] PickFolders(IntPtr owner, string initialFolder)
        {
            object comObject = null;
            IFileOpenDialog dialog = null;
            try
            {
                Type type = Type.GetTypeFromCLSID(new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7"));
                comObject = Activator.CreateInstance(type);
                dialog = (IFileOpenDialog)comObject;
                dialog.SetOptions(0x20 /*pick folders*/ | 0x40 /*force filesystem*/ |
                                  0x200 /*allow multiselect*/ | 0x800 /*path must exist*/);
                dialog.SetTitle(L.T("Choose a workspace folder", "选择工作区文件夹"));
                dialog.SetOkButtonLabel(L.T("Add to Workspaces", "添加到工作区"));

                // Probing a network location here would stall the dialog for the
                // network timeout when it is unreachable, so only local folders
                // are preselected.
                if (!string.IsNullOrEmpty(initialFolder) && !Paths.IsSlowProbe(initialFolder) &&
                    Directory.Exists(initialFolder))
                {
                    IShellItem folder = null;
                    try
                    {
                        Guid iid = typeof(IShellItem).GUID;
                        SHCreateItemFromParsingName(initialFolder, IntPtr.Zero, ref iid, out folder);
                        if (folder != null) dialog.SetFolder(folder);
                    }
                    catch
                    {
                    }
                    finally
                    {
                        if (folder != null) Marshal.ReleaseComObject(folder);
                    }
                }

                int hr = dialog.Show(owner);
                if (hr != 0) return new string[0];

                IShellItemArray results = null;
                List<string> paths = new List<string>();
                try
                {
                    dialog.GetResults(out results);
                    if (results == null) return new string[0];
                    uint count;
                    results.GetCount(out count);
                    for (uint i = 0; i < count; i++)
                    {
                        IShellItem item = null;
                        try
                        {
                            results.GetItemAt(i, out item);
                            if (item == null) continue;
                            IntPtr ptr;
                            item.GetDisplayName(SIGDN_FILESYSPATH, out ptr);
                            if (ptr != IntPtr.Zero)
                            {
                                string value = Marshal.PtrToStringUni(ptr);
                                Marshal.FreeCoTaskMem(ptr);
                                if (!string.IsNullOrEmpty(value)) paths.Add(value);
                            }
                        }
                        finally
                        {
                            if (item != null) Marshal.ReleaseComObject(item);
                        }
                    }
                }
                finally
                {
                    if (results != null) Marshal.ReleaseComObject(results);
                }
                return paths.ToArray();
            }
            catch
            {
                return new string[0];
            }
            finally
            {
                if (dialog != null) Marshal.ReleaseComObject(dialog);
                else if (comObject != null) Marshal.ReleaseComObject(comObject);
            }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHCreateItemFromParsingName(
            string pszPath, IntPtr pbc, ref Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItem ppv);

        [ComImport, Guid("d57c7288-d4ad-4768-be02-9d969532d960"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog
        {
            [PreserveSig]
            int Show(IntPtr hwndOwner);

            void SetFileTypes(uint cFileTypes, IntPtr rgFilterSpec);
            void SetFileTypeIndex(uint iFileType);
            void GetFileTypeIndex(out uint piFileType);
            void Advise(IntPtr pfde, out uint pdwCookie);
            void Unadvise(uint dwCookie);
            void SetOptions(uint fos);
            void GetOptions(out uint pfos);
            void SetDefaultFolder(IShellItem psi);
            void SetFolder(IShellItem psi);
            void GetFolder(out IShellItem ppsi);
            void GetCurrentSelection(out IShellItem ppsi);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);
            void GetResult(out IShellItem ppsi);
            void AddPlace(IShellItem psi, int fdap);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);
            void Close(int hr);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr pFilter);
            void GetResults(out IShellItemArray ppenum);
            void GetSelectedItems(out IShellItemArray ppsai);
        }

        [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem ppsi);
            void GetDisplayName(uint sigdnName, out IntPtr ppszName);
            void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            void Compare(IShellItem psi, uint hint, out int piOrder);
        }

        [ComImport, Guid("b63ea76d-1f85-456f-a19c-48159efa858b"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItemArray
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetPropertyStore(int flags, ref Guid riid, out IntPtr ppv);
            void GetPropertyDescriptionList(IntPtr keyType, ref Guid riid, out IntPtr ppv);
            void GetAttributes(uint attribFlags, uint sfgaoMask, out uint psfgaoAttribs);
            void GetCount(out uint pdwNumItems);
            void GetItemAt(uint dwIndex, out IShellItem ppsi);
            void EnumItems(out IntPtr ppenumShellItems);
        }
    }
}