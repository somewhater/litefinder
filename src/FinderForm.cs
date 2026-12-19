using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using WinTimer = System.Windows.Forms.Timer;

namespace LiteFinder
{
    public partial class FinderForm : Form
    {
        public const string WindowTitle = "LiteFinder";

        private readonly bool _startHidden;
        private bool _suppressShow;
        private bool _ready;
        private bool _handleInitialized;
        private bool _restoreMaximized;

        private AppState _state;
        private List<WorkspaceState> _workspaces = new List<WorkspaceState>();

        private List<FileItem> _items = new List<FileItem>();
        private string _currentPath;
        private string _activeWorkspace;
        private readonly List<string> _history = new List<string>();
        private int _historyIndex = -1;
        private bool _loading;
        private string _loadError;
        private CancellationTokenSource _loadCts;
        private int _loadVersion;

        private readonly HashSet<int> _selected = new HashSet<int>();
        private int _anchor = -1;
        private int _scroll;
        private int _maxScroll;
        private bool _scrollbarDragging;
        private float _scrollbarDragStartY;
        private int _scrollbarDragStartScroll;

        private string _sortColumn = "name";
        private bool _sortAscending = true;
        private bool _showHidden;
        private bool _autoStartOn;

        private int _hoverSidebar = -1;
        private int _hoverRow = -1;
        private int _hoverHeader = -1;
        private string _hot;
        private string _pressed;
        private int _trafficHover = -1;
        private int _trafficPressed = -1;

        private bool _dragPending;
        private Point _dragStart;

        private bool _addressEditing;
        private int _addressResolveVersion;
        private TextBox _addressEdit;
        private bool _renaming;
        private TextBox _renameEdit;
        private int _renameIndex = -1;
        private string _pendingSelectPath;
        private bool _pendingRename;

        private NotifyIcon _notify;
        private TrayBadgeForm _trayBadge;
        private static readonly int[] TrafficKinds = new int[] { 1, 2, 0 };
        private ContextMenuStrip _trayMenu;
        private bool _exiting;

        private WinTimer _saveTimer;
        private WinTimer _toastTimer;
        private WinTimer _loadingTimer;
        private WinTimer _watchTimer;
        private WinTimer _trayRefreshTimer;
        private WinTimer _topMostTimer;
        private WinTimer _probeTimer;
        private FileSystemWatcher _watcher;
        private int _watchRequest;
        private int _slowPollTicks;
        private string _watchPath;
        private string _toast;
        private DateTime _toastUntil;
        private int _spinnerAngle;

        private ToolTip _toolTip;
        private string _toolTipKey;

        private Bitmap _appIconLarge;
        private Icon _windowIcon;
        private readonly Dictionary<string, Image> _menuIcons = new Dictionary<string, Image>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> MenuGlyphs = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "open", "\uE8E5" },
            { "openWith", "\uE7AC" },
            { "reveal", "\uE838" },
            { "cut", "\uE8C6" },
            { "copy", "\uE8C8" },
            { "paste", "\uE77F" },
            { "delete", "\uE74D" },
            { "rename", "\uE8AC" },
            { "properties", "\uE946" },
            { "copyPath", "\uE71B" },
            { "refresh", "\uE72C" },
            { "newFolder", "\uE8F4" },
            { "hidden", "\uE7B3" },
            { "workspace", "\uE8B7" },
            { "powershell", "\uE756" },
            { "terminal", "\uE7C4" },
            { "auto", "\uE713" },
            { "exit", "\uE7E8" }
        };

        // Layout (all in device pixels, refreshed from DIPs).
        private RectangleF _sidebarRect;
        private RectangleF _toolbarRect;
        private RectangleF _headerRect;
        private RectangleF _listRect;
        private RectangleF _statusRect;
        private RectangleF[] _traffic;
        private RectangleF _openRect;
        private RectangleF _logoRect;
        private RectangleF _shortcutRect;
        private RectangleF _languageRect;
        private RectangleF _versionRect;
        private ToolStripMenuItem _trayOpenItem;
        private ToolStripMenuItem _trayExitItem;
        private RectangleF _backRect;
        private RectangleF _forwardRect;
        private RectangleF _upRect;
        private RectangleF _addressRect;
        private RectangleF _addressIconRect;
        private RectangleF _copyRect;
        private RectangleF _plusRect;
        private RectangleF _autoSwitchRect;
        private RectangleF _autoRowRect;
        private RectangleF _welcomeButtonRect;
        private RectangleF _emptyButtonRect;
        private RectangleF _scrollTrackRect;
        private RectangleF _scrollThumbRect;
        private bool _hasScrollbar;

        private int _rowHeight;
        private int _sidebarRowHeight;
        private float _sidebarRowsTop;
        private int _sidebarScroll;
        private int _sidebarMaxScroll;
        private RectangleF _sidebarScrollTrack;
        private RectangleF _sidebarScrollThumb;
        private bool _hasSidebarScrollbar;
        private RectangleF[] _sidebarRowRects = new RectangleF[0];

        private float _nameX;
        private float _nameRight;
        private float _dateX;
        private float _typeX;
        private float _sizeX;
        private float _sizeRight;
        private float _scale = 1f;
        private bool _layoutDirty = true;

        public FinderForm(bool startHidden)
        {
            _startHidden = startHidden;
            _suppressShow = startHidden;
            Text = WindowTitle;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = true;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            DoubleBuffered = true;
            BackColor = Color.White;
            Font = Theme.Body;
            MinimumSize = new Size(680, 420);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            try
            {
                _windowIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }
            if (_windowIcon != null) Icon = _windowIcon;
            LoadLargeAppIcon();

            _state = Store.Load();
            L.Chinese = string.Equals(_state.Language, "zh", StringComparison.OrdinalIgnoreCase);
            _restoreMaximized = _state.Maximized;
            _sortColumn = string.IsNullOrEmpty(_state.SortColumn) ? "name" : _state.SortColumn;
            _sortAscending = _state.SortAscending;
            _showHidden = _state.ShowHidden;
            LoadWorkspacesFromState();
            _autoStartOn = SyncAutoStart();

            _toolTip = new ToolTip();
            _toolTip.InitialDelay = 550;
            _toolTip.ReshowDelay = 100;
            _toolTip.ShowAlways = true;

            _saveTimer = new WinTimer();
            _saveTimer.Interval = 600;
            _saveTimer.Tick += SaveTimerTick;

            _toastTimer = new WinTimer();
            _toastTimer.Interval = 1900;
            _toastTimer.Tick += ToastTimerTick;

            _loadingTimer = new WinTimer();
            _loadingTimer.Interval = 45;
            _loadingTimer.Tick += LoadingTimerTick;

            _watchTimer = new WinTimer();
            _watchTimer.Interval = 450;
            _watchTimer.Tick += WatchTimerTick;

            _trayRefreshTimer = new WinTimer();
            _trayRefreshTimer.Interval = 900;
            _trayRefreshTimer.Tick += TrayRefreshTick;

            _topMostTimer = new WinTimer();
            _topMostTimer.Interval = 1000;
            _topMostTimer.Tick += TopMostTimerTick;

            _probeTimer = new WinTimer();
            _probeTimer.Interval = 4000;
            _probeTimer.Tick += ProbeTimerTick;

            PathProbe.Changed += ProbeChanged;

            CreateAddressEditor();
            CreateRenameEditor();
            CreateTray();
            CreateTrayBadge();
        }

        private void CreateTrayBadge()
        {
            _trayBadge = new TrayBadgeForm(_windowIcon != null ? _windowIcon : SystemIcons.Application);
            _trayBadge.RestoreRequested += delegate { ShowFromTray(); };
            _trayBadge.ContextRequested += delegate { ShowTrayMenu(); };
        }

        // The popup is positioned in physical pixels next to the badge and
        // clamped to the monitor it is on. ToolStripDropDown computes its own
        // location with the system DPI, which places it far from the pointer
        // on a mixed-DPI or multi-monitor desktop.
        private void ShowTrayMenu()
        {
            if (_trayMenu == null || _trayBadge == null) return;
            try
            {
                Rectangle anchor = _trayBadge.ScreenRect;
                if (anchor.IsEmpty) anchor = new Rectangle(Cursor.Position.X, Cursor.Position.Y, 1, 1);
                _trayMenu.Show(anchor.Left, anchor.Top);
                PlaceDropDown(_trayMenu, anchor);
            }
            catch (Exception ex)
            {
                Trace.Write("tray menu: " + ex.Message);
            }
        }

        private void PlaceDropDown(ToolStripDropDown menu, Rectangle anchor)
        {
            if (!menu.IsHandleCreated || anchor.IsEmpty) return;
            Native.RECT raw;
            if (!Native.GetWindowRect(menu.Handle, out raw)) return;
            int width = raw.Right - raw.Left;
            int height = raw.Bottom - raw.Top;
            if (width <= 0 || height <= 0) return;
            Rectangle work = Native.WorkAreaAtPoint(anchor.Left + anchor.Width / 2, anchor.Top + anchor.Height / 2);
            int gap = Px(6);
            int x = anchor.Right - width;
            int y = anchor.Top - height - gap;
            if (y < work.Top) y = anchor.Bottom + gap;
            if (x + width > work.Right) x = work.Right - width;
            if (x < work.Left) x = work.Left;
            if (y + height > work.Bottom) y = work.Bottom - height;
            if (y < work.Top) y = work.Top;
            if (x != raw.Left || y != raw.Top)
            {
                Native.SetWindowPos(menu.Handle, IntPtr.Zero, x, y, 0, 0,
                    Native.SwpNoSize | Native.SwpNoZOrder | Native.SwpNoActivate);
            }
            Trace.Write("tray menu placed at " + x + "," + y + " size " + width + "x" + height +
                " badge " + anchor.ToString());
        }

        private void ShowTrayBadge()
        {
            if (_trayBadge == null) return;
            try
            {
                _trayBadge.ShowNearTray();
            }
            catch (Exception ex)
            {
                Trace.Write("tray badge: " + ex.Message);
            }
        }

        private void HideTrayBadge()
        {
            if (_trayBadge == null || !_trayBadge.Visible) return;
            try { _trayBadge.Hide(); } catch { }
        }

        protected override void SetVisibleCore(bool value)
        {
            if (value && _suppressShow)
            {
                _suppressShow = false;
                if (!IsHandleCreated) CreateHandle();
                base.SetVisibleCore(false);
                return;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_handleInitialized) return;
            _handleInitialized = true;
            UpdateScale();
            MinimumSize = new Size(Px(900), Px(560));
            ApplyEditFonts();
            ForceChildHandles();
            ApplyBounds();
            _layoutDirty = true;
            RecalcLayout();
            UpdateRegion();
            _ready = true;
            StartInitialNavigation();
            RefreshWorkspaceProbes();
            if (_probeTimer != null) _probeTimer.Start();
            RefreshTrayIcon();
            if (_trayRefreshTimer != null) _trayRefreshTimer.Start();
            if (_startHidden) ShowTrayBadge();
            Invalidate();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            RefreshTrayIcon();
            if (_startHidden)
            {
                Hide();
                ShowTrayBadge();
                return;
            }
            HideTrayBadge();
            Trace.Write("shown -> " + WindowState + " native=" + Native.GetWindowRectangle(Handle));
            // WinForms shows a form for the first time in its normal state even
            // when WindowState was set before the handle existed.
            if (_restoreMaximized)
            {
                _restoreMaximized = false;
                if (WindowState != FormWindowState.Maximized) WindowState = FormWindowState.Maximized;
            }
            Focus();
            BringToFrontTemporarily();
        }

        private void BringToFrontTemporarily()
        {
            TopMost = true;
            if (_topMostTimer != null)
            {
                _topMostTimer.Stop();
                _topMostTimer.Start();
            }
            Native.ForceForeground(Handle);
        }

        private void TopMostTimerTick(object sender, EventArgs e)
        {
            if (_topMostTimer != null) _topMostTimer.Stop();
            if (!IsDisposed) TopMost = false;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }
            SaveNow();
            if (_notify != null)
            {
                _notify.Visible = false;
                _notify.Dispose();
                _notify = null;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_loadCts != null)
            {
                try { _loadCts.Cancel(); } catch { }
            }
            DisposeWatcher();
            if (_saveTimer != null) _saveTimer.Dispose();
            if (_toastTimer != null) _toastTimer.Dispose();
            if (_loadingTimer != null) _loadingTimer.Dispose();
            if (_watchTimer != null) _watchTimer.Dispose();
            if (_trayRefreshTimer != null) _trayRefreshTimer.Dispose();
            if (_topMostTimer != null) _topMostTimer.Dispose();
            if (_probeTimer != null) _probeTimer.Dispose();
            PathProbe.Changed -= ProbeChanged;
            if (_toolTip != null) _toolTip.Dispose();
            if (_trayBadge != null) _trayBadge.Dispose();
            if (_trayMenu != null) _trayMenu.Dispose();
            foreach (Image icon in _menuIcons.Values)
            {
                if (icon != null) icon.Dispose();
            }
            _menuIcons.Clear();
            if (_addressEdit != null) _addressEdit.Dispose();
            if (_renameEdit != null) _renameEdit.Dispose();
            if (_appIconLarge != null) _appIconLarge.Dispose();
            if (_windowIcon != null) _windowIcon.Dispose();
            base.OnFormClosed(e);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        private void LoadLargeAppIcon()
        {
            try
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.png"))
                {
                    if (stream == null) return;
                    using (Image source = Image.FromStream(stream))
                    {
                        _appIconLarge = new Bitmap(source);
                    }
                }
            }
            catch
            {
            }
        }

        private void LoadWorkspacesFromState()
        {
            _workspaces = new List<WorkspaceState>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (WorkspaceState workspace in _state.Workspaces)
            {
                if (workspace == null) continue;
                string path = Paths.Normalize(workspace.Path);
                if (path == null || seen.Contains(path)) continue;
                seen.Add(path);
                WorkspaceState copy = new WorkspaceState();
                copy.Path = path;
                _workspaces.Add(copy);
            }
        }

        private bool SyncAutoStart()
        {
            bool enabled = AutoStart.IsEnabled();
            if (_state != null && _state.AutoStart)
            {
                if (AutoStart.Enable()) enabled = true;
                else enabled = AutoStart.IsEnabled();
            }
            else if (enabled)
            {
                if (AutoStart.Disable()) enabled = false;
                else enabled = AutoStart.IsEnabled();
            }
            return enabled;
        }

        private void CreateAddressEditor()
        {
            _addressEdit = new TextBox();
            _addressEdit.BorderStyle = BorderStyle.None;
            _addressEdit.Font = Theme.Body;
            _addressEdit.BackColor = Color.White;
            _addressEdit.ForeColor = Theme.TextPrimary;
            _addressEdit.Visible = false;
            _addressEdit.KeyDown += AddressEditKeyDown;
            _addressEdit.LostFocus += AddressEditLostFocus;
            Controls.Add(_addressEdit);
        }

        private void CreateTray()
        {
            _notify = new NotifyIcon();
            _notify.Icon = _windowIcon != null ? _windowIcon : SystemIcons.Application;
            _notify.Text = L.T("LiteFinder · File Workspaces", "轻寻 · 文件工作区");
            _notify.Visible = false;
            _notify.DoubleClick += delegate { ShowFromTray(); };
            _notify.MouseClick += NotifyMouseClick;

            _trayMenu = new MacContextMenuStrip();
            _trayMenu.Renderer = new MacMenuRenderer(delegate { return S; });
            _trayMenu.Font = Theme.MenuFont;
            _trayMenu.Padding = new Padding(6, 6, 6, 6);
            _trayMenu.ShowImageMargin = true;
            _trayMenu.ShowCheckMargin = false;
            _trayMenu.ImageScalingSize = new Size(Px(18), Px(18));
            _trayMenu.DropShadowEnabled = true;
            _trayMenu.MinimumSize = new Size(Px(180), 0);

            _trayOpenItem = MakeItem(L.T("Open LiteFinder", "打开轻寻"), "open", delegate { ShowFromTray(); });
            _trayExitItem = MakeItem(L.T("Exit LiteFinder", "退出轻寻"), "exit", delegate { ExitApplication(); });

            _trayMenu.Items.Add(_trayOpenItem);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(_trayExitItem);
            StyleMenu(_trayMenu);
            _notify.ContextMenuStrip = _trayMenu;
        }

        private void NotifyMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) ShowFromTray();
        }

        private void TrayRefreshTick(object sender, EventArgs e)
        {
            if (_trayRefreshTimer != null) _trayRefreshTimer.Stop();
            RefreshTrayIcon();
        }

        private void RefreshTrayIcon()
        {
            if (_notify == null) return;
            try
            {
                _notify.Visible = false;
                _notify.Visible = true;
            }
            catch
            {
            }
        }

        private void ShowFromTray()
        {
            _suppressShow = false;
            HideTrayBadge();
            if (_notify != null) _notify.Visible = true;
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            EnsureWindowOnScreen();
            Activate();
            BringToFront();
            BringToFrontTemporarily();
            Invalidate();
        }

        private void HideToTray()
        {
            if (_topMostTimer != null) _topMostTimer.Stop();
            TopMost = false;
            SaveNow();
            Hide();
            ShowTrayBadge();
            RefreshTrayIcon();
        }

        private void ExitApplication()
        {
            _exiting = true;
            SaveNow();
            HideTrayBadge();
            if (_notify != null) _notify.Visible = false;
            Close();
        }

        private void SaveTimerTick(object sender, EventArgs e)
        {
            _saveTimer.Stop();
            SaveNow();
        }

        private void SaveSoon()
        {
            if (!_ready) return;
            CaptureState();
            if (_saveTimer == null) return;
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        private void SaveNow()
        {
            if (_saveTimer != null) _saveTimer.Stop();
            CaptureState();
            Store.Save(_state);
        }

        private void CaptureState()
        {
            _state.Workspaces = new List<WorkspaceState>(_workspaces);
            _state.ActivePath = _currentPath ?? string.Empty;
            _state.SortColumn = _sortColumn;
            _state.SortAscending = _sortAscending;
            _state.ShowHidden = _showHidden;
            _state.AutoStart = _autoStartOn;
            _state.FirstRun = false;

            Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            if (bounds.Width > 0 && bounds.Height > 0)
            {
                _state.WinX = bounds.X;
                _state.WinY = bounds.Y;
                _state.WinW = bounds.Width;
                _state.WinH = bounds.Height;
            }
            _state.Maximized = WindowState == FormWindowState.Maximized;
        }

        // A window can end up entirely off-screen when a monitor is
        // disconnected or a stale position was restored. Bring it back to the
        // nearest available work area instead of leaving an unreachable window.
        private void EnsureWindowOnScreen()
        {
            if (IsDisposed || !IsHandleCreated || !Visible) return;
            if (WindowState == FormWindowState.Minimized) return;
            try
            {
                Rectangle rect = Native.GetWindowRectangle(Handle);
                if (rect.IsEmpty || Native.IsRectVisible(rect, Math.Max(40, Px(80)))) return;
                Trace.Write("window off-screen at " + rect + " state " + WindowState);

                bool wasMaximized = WindowState == FormWindowState.Maximized;
                if (wasMaximized) WindowState = FormWindowState.Normal;

                Rectangle work = Native.PrimaryWorkArea();
                Rectangle normal = Native.GetWindowRectangle(Handle);
                int width = Math.Min(normal.Width > 0 ? normal.Width : Px(1180), work.Width);
                int height = Math.Min(normal.Height > 0 ? normal.Height : Px(760), work.Height);
                if (width < Px(640)) width = Math.Min(Px(640), work.Width);
                if (height < Px(420)) height = Math.Min(Px(420), work.Height);
                Bounds = new Rectangle(work.Left + (work.Width - width) / 2,
                    work.Top + (work.Height - height) / 2, width, height);
                if (wasMaximized) WindowState = FormWindowState.Maximized;
                _layoutDirty = true;
                Invalidate();
            }
            catch (Exception ex)
            {
                Trace.Write("ensure on-screen: " + ex.Message);
            }
        }

        private void ApplyEditFonts()
        {
            try
            {
                Font font = Theme.ControlFont(S);
                if (_addressEdit != null) _addressEdit.Font = font;
                if (_renameEdit != null) _renameEdit.Font = font;
            }
            catch
            {
            }
        }

        private void ForceChildHandles()
        {
            // Create the editors' handles up front so that a click never
            // creates a window inside a mouse event.
            try
            {
                if (_addressEdit != null && _addressEdit.IsHandleCreated == false && !IsDisposed)
                {
                    IntPtr addressHandle = _addressEdit.Handle;
                }
                if (_renameEdit != null && _renameEdit.IsHandleCreated == false && !IsDisposed)
                {
                    IntPtr renameHandle = _renameEdit.Handle;
                }
            }
            catch
            {
            }
        }

        private void RefreshWorkspaceProbes()
        {
            foreach (WorkspaceState workspace in _workspaces)
            {
                PathProbe.Refresh(workspace.Path);
            }
            if (!string.IsNullOrEmpty(_currentPath)) PathProbe.Refresh(_currentPath);
        }

        private void ProbeTimerTick(object sender, EventArgs e)
        {
            if (_probeTimer != null) _probeTimer.Stop();
            if (IsDisposed) return;
            RefreshWorkspaceProbes();

            // Locations that get no change notifications are re-listed periodically.
            if (!string.IsNullOrEmpty(_currentPath) && !_loading && !_renaming &&
                Paths.IsSlowProbe(_currentPath) && ++_slowPollTicks >= 2)
            {
                _slowPollTicks = 0;
                Reload();
            }
            if (_probeTimer != null) _probeTimer.Start();
        }

        private void ProbeChanged()
        {
            try
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(new Action(delegate
                {
                    if (!IsDisposed) Invalidate();
                }));
            }
            catch
            {
            }
        }

        private void ApplyBounds()
        {
            Rectangle working = Native.PrimaryWorkArea();
            float s = S;
            int defaultW = Math.Min((int)(1180 * s), working.Width - Px(40));
            int defaultH = Math.Min((int)(760 * s), working.Height - Px(40));
            Rectangle bounds = new Rectangle(
                working.X + (working.Width - defaultW) / 2,
                working.Y + (working.Height - defaultH) / 2,
                defaultW, defaultH);
            Rectangle area = working;

            if (_state.WinW > 200 && _state.WinH > 160)
            {
                Rectangle saved = new Rectangle(_state.WinX, _state.WinY, _state.WinW, _state.WinH);
                Rectangle? visible = Native.FindWorkAreaForRect(saved, Px(80));
                if (visible.HasValue)
                {
                    bounds = saved;
                    area = visible.Value;
                }
            }

            // When the saved window straddles two monitors, maximize on the
            // monitor that holds most of it.
            Rectangle? exact = Native.FindWorkAreaForRect(bounds, Math.Max(1, Math.Min(bounds.Width, bounds.Height) / 2));
            if (exact.HasValue) area = exact.Value;

            int minW = Math.Min(Px(760), area.Width);
            int minH = Math.Min(Px(460), area.Height);
            int width = Math.Max(minW, Math.Min(bounds.Width, area.Width));
            int height = Math.Max(minH, Math.Min(bounds.Height, area.Height));
            int x = Math.Max(area.Left, Math.Min(bounds.X, area.Right - width));
            int y = Math.Max(area.Top, Math.Min(bounds.Y, area.Bottom - height));
            Bounds = new Rectangle(x, y, width, height);

            if (_state.Maximized)
            {
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                WindowState = FormWindowState.Normal;
            }
            Trace.Write("apply bounds -> " + WindowState + " state.maximized=" + _state.Maximized +
                " native=" + (IsHandleCreated ? Native.GetWindowRectangle(Handle).ToString() : "no handle"));
        }

        private void StartInitialNavigation()
        {
            string path = null;
            if (!string.IsNullOrEmpty(_state.ActivePath) && CanReach(_state.ActivePath))
            {
                path = Paths.Normalize(_state.ActivePath);
            }
            if (path == null)
            {
                foreach (WorkspaceState workspace in _workspaces)
                {
                    if (CanReach(workspace.Path))
                    {
                        path = workspace.Path;
                        break;
                    }
                }
            }

            if (path != null)
            {
                NavigateTo(path, true);
            }
            else
            {
                ClearWorkspaceView();
            }
        }

        private void NavigateTo(string path, bool addHistory)
        {
            string normalized = Paths.Normalize(path);
            if (normalized == null || !CanReach(normalized))
            {
                ShowToast(L.T("Folder not found", "找不到这个文件夹"));
                return;
            }
            PathProbe.Refresh(normalized);

            if (_addressEditing) EndAddressEdit(false);
            bool changed = !string.Equals(normalized, _currentPath, StringComparison.OrdinalIgnoreCase);
            _currentPath = normalized;
            _activeWorkspace = FindWorkspaceForPath(normalized);
            if (_activeWorkspace != null) EnsureWorkspaceVisible(_activeWorkspace);
            _state.ActivePath = normalized;
            if (changed)
            {
                _selected.Clear();
                _anchor = -1;
            }

            if (addHistory)
            {
                if (_historyIndex < _history.Count - 1)
                {
                    _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);
                }
                if (_history.Count == 0 || !string.Equals(_history[_history.Count - 1], normalized, StringComparison.OrdinalIgnoreCase))
                {
                    _history.Add(normalized);
                    if (_history.Count > 100)
                    {
                        _history.RemoveAt(0);
                    }
                    _historyIndex = _history.Count - 1;
                }
                else
                {
                    _historyIndex = _history.Count - 1;
                }
            }

            SaveSoon();
            LoadCurrent();
            Invalidate();
        }

        private void LoadCurrent()
        {
            if (_currentPath == null) return;
            if (_loadCts != null)
            {
                try { _loadCts.Cancel(); } catch { }
                _loadCts.Dispose();
            }
            _loadCts = new CancellationTokenSource();
            CancellationToken token = _loadCts.Token;
            int version = ++_loadVersion;
            string path = _currentPath;
            bool showHidden = _showHidden;

            _loading = true;
            _loadError = null;
            _items = new List<FileItem>();
            _selected.Clear();
            _anchor = -1;
            _scroll = 0;
            _loadError = null;
            SetupWatcher(path);
            if (_loadingTimer != null) _loadingTimer.Start();
            _layoutDirty = true;
            Invalidate();

            Task<FileLoadResult> task = Task.Run(delegate
            {
                return FileLoader.Load(path, showHidden, token);
            }, token);

            task.ContinueWith(delegate(Task<FileLoadResult> finished)
            {
                try
                {
                    BeginInvoke(new Action(delegate { OnLoadFinished(version, path, finished); }));
                }
                catch
                {
                }
            });
        }

        private void OnLoadFinished(int version, string path, Task<FileLoadResult> task)
        {
            if (IsDisposed || version != _loadVersion) return;
            if (!string.Equals(path, _currentPath, StringComparison.OrdinalIgnoreCase)) return;
            if (_renaming) CancelRename();

            _loading = false;
            if (_loadingTimer != null) _loadingTimer.Stop();

            if (task.IsCanceled)
            {
                Invalidate();
                return;
            }

            if (task.IsFaulted)
            {
                _loadError = L.T("Problem reading this folder", "读取文件夹时出现问题");
                _items = new List<FileItem>();
            }
            else
            {
                FileLoadResult result = task.Result;
                _items = result.Items ?? new List<FileItem>();
                _loadError = result.Error;
                FileLoader.Sort(_items, _sortColumn, _sortAscending);
            }

            _selected.Clear();
            _anchor = -1;
            _scroll = 0;
            _layoutDirty = true;
            RecalcLayout();
            if (!string.IsNullOrEmpty(_pendingSelectPath))
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    if (string.Equals(_items[i].FullPath, _pendingSelectPath, StringComparison.OrdinalIgnoreCase))
                    {
                        _selected.Add(i);
                        _anchor = i;
                        EnsureRowVisible(i);
                        break;
                    }
                }
                _pendingSelectPath = null;
            }
            if (_pendingRename)
            {
                _pendingRename = false;
                BeginRenameSelected();
            }
            Invalidate();
        }

        private void Reload()
        {
            if (_currentPath == null) return;
            LoadCurrent();
        }

        private void ClearWorkspaceView()
        {
            if (_loadCts != null)
            {
                try { _loadCts.Cancel(); } catch { }
                _loadCts.Dispose();
                _loadCts = null;
            }
            _loadVersion++;
            _loading = false;
            DisposeWatcher();
            if (_loadingTimer != null) _loadingTimer.Stop();
            _currentPath = null;
            _activeWorkspace = null;
            _items = new List<FileItem>();
            _selected.Clear();
            _anchor = -1;
            _scroll = 0;
            _maxScroll = 0;
            _loadError = null;
            _history.Clear();
            _historyIndex = -1;
            _state.ActivePath = string.Empty;
            SaveSoon();
            _layoutDirty = true;
            Invalidate();
        }

        private string FindWorkspaceForPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string best = null;
            foreach (WorkspaceState workspace in _workspaces)
            {
                if (Paths.Contains(workspace.Path, path))
                {
                    if (best == null || workspace.Path.Length > best.Length) best = workspace.Path;
                }
            }
            return best;
        }

        private void ToggleLanguage()
        {
            L.Chinese = !L.Chinese;
            _state.Language = L.LanguageCode;
            SaveSoon();
            FileLoader.ClearTypeCache();
            if (_notify != null)
            {
                _notify.Text = L.T("LiteFinder · File Workspaces", "轻寻 · 文件工作区");
            }
            if (_trayOpenItem != null) _trayOpenItem.Text = L.T("Open LiteFinder", "打开轻寻");
            if (_trayExitItem != null) _trayExitItem.Text = L.T("Exit LiteFinder", "退出轻寻");
            Reload();
            Invalidate();
        }

        private void ShowShortcutHelp()
        {
            using (ShortcutHelpForm form = new ShortcutHelpForm(S))
            {
                form.ShowDialog(this);
            }
        }

        private void AddWorkspaceForTypedPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            foreach (WorkspaceState workspace in _workspaces)
            {
                if (string.Equals(Paths.Normalize(workspace.Path), path, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }
            WorkspaceState state = new WorkspaceState();
            state.Path = path;
            _workspaces.Add(state);
            _layoutDirty = true;
            SaveSoon();
            Invalidate();
        }

        private void OpenWorkspacePicker()
        {
            string initial = _currentPath;
            if (string.IsNullOrEmpty(initial))
            {
                foreach (WorkspaceState workspace in _workspaces)
                {
                    if (PathProbe.Exists(workspace.Path))
                    {
                        initial = workspace.Path;
                        break;
                    }
                }
            }

            string[] picked = Native.PickFolders(Handle, initial);
            if (picked == null || picked.Length == 0) return;

            int added = 0;
            string firstAdded = null;
            foreach (string raw in picked)
            {
                string path = Paths.Normalize(raw);
                if (path == null) continue;
                bool exists = false;
                foreach (WorkspaceState workspace in _workspaces)
                {
                    if (string.Equals(workspace.Path, path, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
                if (exists) continue;
                WorkspaceState state = new WorkspaceState();
                state.Path = path;
                _workspaces.Add(state);
                added++;
                if (firstAdded == null) firstAdded = path;
            }

            SaveSoon();
            _layoutDirty = true;
            Invalidate();

            if (added > 0)
            {
                ShowToast(added == 1
                    ? L.T("Workspace added", "已添加工作区")
                    : L.F("{0} workspaces added", "已添加 {0} 个工作区", added));
                if (firstAdded != null) NavigateTo(firstAdded, true);
            }
            else
            {
                ShowToast(L.T("These folders are already in your workspaces", "这些文件夹已经在工作区里了"));
            }
        }

        private void ActivateWorkspace(WorkspaceState workspace)
        {
            if (workspace == null) return;
            PathProbe.Refresh(workspace.Path);
            if (!CanReach(workspace.Path))
            {
                ShowToast(L.T("This folder no longer exists", "这个文件夹已经不存在了"));
                return;
            }
            NavigateTo(workspace.Path, true);
        }

        private void RemoveWorkspace(WorkspaceState workspace)
        {
            if (workspace == null) return;
            _workspaces.Remove(workspace);
            PathProbe.Forget(workspace.Path);
            bool affected = _currentPath != null &&
                (string.Equals(workspace.Path, _currentPath, StringComparison.OrdinalIgnoreCase) ||
                 Paths.Contains(workspace.Path, _currentPath));
            SaveSoon();
            _layoutDirty = true;
            Invalidate();

            if (affected)
            {
                string next = null;
                foreach (WorkspaceState candidate in _workspaces)
                {
                    if (PathProbe.Exists(candidate.Path))
                    {
                        next = candidate.Path;
                        break;
                    }
                }
                if (next != null) NavigateTo(next, false);
                else ClearWorkspaceView();
            }
            ShowToast(L.T("Removed from workspaces", "已从工作区移除"));
        }

        private void GoBack()
        {
            if (_historyIndex <= 0) return;
            _historyIndex--;
            NavigateTo(_history[_historyIndex], false);
        }

        private void GoForward()
        {
            if (_historyIndex < 0 || _historyIndex >= _history.Count - 1) return;
            _historyIndex++;
            NavigateTo(_history[_historyIndex], false);
        }

        private void GoUp()
        {
            if (_currentPath == null) return;
            try
            {
                DirectoryInfo info = new DirectoryInfo(_currentPath);
                DirectoryInfo parent = info.Parent;
                if (parent == null)
                {
                    ShowToast(L.T("Already at the top level", "已经是最顶层了"));
                    return;
                }
                NavigateTo(parent.FullName, true);
            }
            catch
            {
                ShowToast(L.T("Cannot go up one level", "无法返回上一级"));
            }
        }

        private void SortBy(string column)
        {
            if (string.Equals(_sortColumn, column, StringComparison.Ordinal))
            {
                _sortAscending = !_sortAscending;
            }
            else
            {
                _sortColumn = column;
                _sortAscending = true;
            }
            FileLoader.Sort(_items, _sortColumn, _sortAscending);
            _selected.Clear();
            _anchor = -1;
            SaveSoon();
            _layoutDirty = true;
            Invalidate();
        }

        private void ToggleAutoStart()
        {
            if (_autoStartOn)
            {
                if (AutoStart.Disable())
                {
                    _autoStartOn = false;
                    ShowToast(L.T("Launch at startup disabled", "已关闭开机自动启动"));
                }
                else
                {
                    ShowToast(L.T("Could not change startup settings", "无法修改开机启动设置"));
                }
            }
            else
            {
                if (AutoStart.Enable())
                {
                    _autoStartOn = true;
                    ShowToast(L.T("Launch at startup enabled", "已开启开机自动启动"));
                }
                else
                {
                    ShowToast(L.T("Could not change startup settings", "无法修改开机启动设置"));
                }
            }
            _state.AutoStart = _autoStartOn;
            SaveSoon();
            Invalidate();
        }

        private void BeginAddressEdit()
        {
            if (_currentPath == null)
            {
                ShowToast(L.T("Open a workspace first", "先打开一个工作区"));
                return;
            }
            if (_addressEdit == null || _addressEdit.IsDisposed) return;
            _addressEditing = true;
            _addressEdit.Text = _currentPath;
            _addressEdit.Bounds = AddressEditBounds();
            _addressEdit.Visible = true;
            _addressEdit.BringToFront();
            _addressEdit.Focus();
            _addressEdit.SelectAll();
            Trace.Write("address edit begin, focused=" + _addressEdit.Focused);
            Invalidate();
        }

        private Rectangle AddressEditBounds()
        {
            float s = S;
            int editX = (int)Math.Round(_addressRect.X + 33f * s);
            int editW = (int)Math.Round(_addressRect.Width - 33f * s - 42f * s);
            int editH = Math.Max(16, (int)Math.Round(22f * s));
            int editY = (int)Math.Round(_addressRect.Y + (_addressRect.Height - editH) / 2f);
            return new Rectangle(editX, editY, Math.Max(20, editW), editH);
        }

        private void EndAddressEdit(bool apply)
        {
            if (!_addressEditing) return;
            _addressEditing = false;
            string value = _addressEdit.Text;
            _addressEdit.Visible = false;
            Focus();
            Invalidate();
            Trace.Write("address edit end, apply=" + apply + " value=" + value);
            if (!apply) return;

            string normalized = Paths.Normalize(value);
            if (normalized == null)
            {
                ShowToast(L.T("Invalid path", "路径无效"));
                return;
            }

            // Existence is checked off the UI thread: a typed path may point at
            // an unreachable network location whose probe takes tens of seconds.
            int version = ++_addressResolveVersion;
            bool directory = false;
            bool file = false;
            Task probe = Task.Factory.StartNew(delegate
            {
                try
                {
                    directory = Directory.Exists(normalized);
                    file = !directory && File.Exists(normalized);
                }
                catch
                {
                    directory = false;
                    file = false;
                }
            });
            probe.ContinueWith(delegate
            {
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        if (IsDisposed || version != _addressResolveVersion) return;
                        ApplyResolvedAddress(normalized, directory, file);
                    }));
                }
                catch
                {
                }
            });
        }

        private void ApplyResolvedAddress(string path, bool directory, bool file)
        {
            if (directory)
            {
                PathProbe.Refresh(path);
                AddWorkspaceForTypedPath(path);
                NavigateTo(path, true);
            }
            else if (file)
            {
                OpenPath(path);
            }
            else
            {
                ShowToast(L.T("Path does not exist", "路径不存在"));
            }
        }

        private bool CanReach(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            // Only cheap, local checks may run on the UI thread.
            if (Paths.IsSlowProbe(path)) return PathProbe.Exists(path);
            return Directory.Exists(path);
        }

        private void AddressEditKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                EndAddressEdit(true);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                EndAddressEdit(false);
            }
        }

        private void AddressEditLostFocus(object sender, EventArgs e)
        {
            // Never hide the editor or move focus while WM_KILLFOCUS is being
            // dispatched: that re-enters WinForms focus logic. Check after the
            // current message has finished.
            Trace.Write("address edit lost focus, editing=" + _addressEditing);
            try
            {
                BeginInvoke(new Action(delegate
                {
                    if (_addressEditing && _addressEdit != null && !_addressEdit.Focused) EndAddressEdit(false);
                }));
            }
            catch
            {
            }
        }

        private void CopyAddress()
        {
            if (string.IsNullOrEmpty(_currentPath))
            {
                ShowToast(L.T("No address to copy", "当前没有可复制的地址"));
                return;
            }
            try
            {
                Clipboard.SetText(_currentPath);
                ShowToast(L.T("Path copied", "已复制路径"));
            }
            catch
            {
                ShowToast(L.T("Copy failed; try again", "复制失败，请稍后再试"));
            }
        }

        private void OpenPath(string path)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = path;
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch
            {
                ShowToast(L.T("Could not open this item", "无法打开这个项目"));
            }
        }

        private void OpenItem(FileItem item)
        {
            if (item == null) return;
            if (item.IsFolder) NavigateTo(item.FullPath, true);
            else OpenPath(item.FullPath);
        }

        private void RevealInExplorer(string path)
        {
            try
            {
                if (CanReach(path))
                {
                    Process.Start("explorer.exe", "\"" + path + "\"");
                }
                else
                {
                    Process.Start("explorer.exe", "/select,\"" + path + "\"");
                }
            }
            catch
            {
                ShowToast(L.T("Could not open Explorer", "无法打开资源管理器"));
            }
        }

        private void ShowContextAt(Point location)
        {
            EnsureLayout();
            int sidebarIndex = SidebarIndexAt(location);
            if (sidebarIndex >= 0 && sidebarIndex < _workspaces.Count)
            {
                WorkspaceState workspace = _workspaces[sidebarIndex];
                _activeWorkspace = FindWorkspaceForPath(_currentPath);
                ShowWorkspaceMenu(workspace, location);
                return;
            }

            if (_currentPath == null)
            {
                ShowBackgroundMenu(location);
                return;
            }

            int row = IndexAt(location);
            if (row >= 0)
            {
                if (!_selected.Contains(row))
                {
                    _selected.Clear();
                    _selected.Add(row);
                    _anchor = row;
                    Invalidate();
                }
                ShowFileMenu(location);
            }
            else
            {
                ShowBackgroundMenu(location);
            }
        }

        private void SetupWatcher(string path)
        {
            DisposeWatcher();
            if (string.IsNullOrEmpty(path)) return;

            // Change notifications open a handle on the folder, which blocks
            // for the network timeout when a share is unreachable. Such
            // locations are refreshed by polling (see ProbeTimerTick) instead.
            if (Paths.IsSlowProbe(path)) return;

            int request = _watchRequest;
            _watchPath = path;
            // The watcher is created and started off the UI thread: even a
            // local disk that is spinning up must not stall the window.
            Task.Factory.StartNew(delegate
            {
                FileSystemWatcher watcher = new FileSystemWatcher(path);
                watcher.IncludeSubdirectories = false;
                watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName |
                                        NotifyFilters.LastWrite | NotifyFilters.Size |
                                        NotifyFilters.CreationTime | NotifyFilters.Attributes;
                watcher.Changed += WatchEvent;
                watcher.Created += WatchEvent;
                watcher.Deleted += WatchEvent;
                watcher.Renamed += WatchRenamed;
                watcher.Error += WatchError;
                watcher.EnableRaisingEvents = true;
                return watcher;
            }).ContinueWith(delegate(Task<FileSystemWatcher> task)
            {
                FileSystemWatcher created =
                    task.Status == TaskStatus.RanToCompletion ? task.Result : null;
                try
                {
                    BeginInvoke(new Action(delegate { AttachWatcher(request, path, created); }));
                }
                catch
                {
                    ReleaseWatcher(created);
                }
            });
        }

        private void AttachWatcher(int request, string path, FileSystemWatcher watcher)
        {
            if (IsDisposed || watcher == null || request != _watchRequest ||
                !string.Equals(path, _watchPath, StringComparison.OrdinalIgnoreCase))
            {
                ReleaseWatcher(watcher);
                return;
            }
            _watcher = watcher;
        }

        private static void ReleaseWatcher(FileSystemWatcher watcher)
        {
            if (watcher == null) return;
            try
            {
                watcher.EnableRaisingEvents = false;
            }
            catch
            {
            }
            try
            {
                watcher.Dispose();
            }
            catch
            {
            }
        }

        private void DisposeWatcher()
        {
            _watchRequest++;
            ReleaseWatcher(_watcher);
            _watcher = null;
            _watchPath = null;
        }

        private void WatchEvent(object sender, FileSystemEventArgs e)
        {
            if (IsIgnorableWatcherPath(e.FullPath)) return;
            RequestWatchReload();
        }

        private void WatchRenamed(object sender, RenamedEventArgs e)
        {
            if (IsIgnorableWatcherPath(e.FullPath)) return;
            RequestWatchReload();
        }

        private void WatchError(object sender, ErrorEventArgs e)
        {
            RequestWatchReload();
        }

        private bool IsIgnorableWatcherPath(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return false;
            try
            {
                string config = Store.ConfigPath;
                if (string.Equals(fullPath, config, StringComparison.OrdinalIgnoreCase)) return true;
                if (fullPath.StartsWith(config + ".", StringComparison.OrdinalIgnoreCase)) return true;
                string name = Path.GetFileName(fullPath);
                if (name.StartsWith(".litefinder-write-", StringComparison.OrdinalIgnoreCase)) return true;
            }
            catch
            {
            }
            return false;
        }

        private void RequestWatchReload()
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    if (_watchTimer == null) return;
                    _watchTimer.Stop();
                    _watchTimer.Start();
                }));
            }
            catch
            {
            }
        }

        private void WatchTimerTick(object sender, EventArgs e)
        {
            _watchTimer.Stop();
            if (_currentPath == null) return;
            if (_renaming) return;
            if (_loading)
            {
                _watchTimer.Start();
                return;
            }
            Reload();
        }

        private void ShowFileMenu(Point position)
        {
            List<int> indices = GetSelectedIndices();
            if (indices.Count == 0)
            {
                ShowBackgroundMenu(position);
                return;
            }
            FileItem first = _items[indices[0]];
            bool single = indices.Count == 1;

            ToolStripMenuItem open = MakeItem(L.T("Open", "打开"), "open", delegate { OpenItem(first); });
            open.Enabled = single;
            SetShortcut(open, "Enter");
            ToolStripMenuItem openWith = MakeItem(L.T("Open with…", "打开方式…"), "openWith", delegate { FileOps.OpenWith(first.FullPath); });
            openWith.Enabled = single && !first.IsFolder;
            ToolStripMenuItem reveal = MakeItem(L.T("Show in Explorer", "在资源管理器中显示"), "reveal", delegate { RevealInExplorer(first.FullPath); });
            bool shellAvailable = !string.IsNullOrEmpty(_currentPath) && CanReach(_currentPath);
            ToolStripMenuItem shell = MakeItem(L.T("Open in Windows PowerShell", "在 Windows PowerShell 中打开"), "powershell", delegate { FileOps.OpenPowerShell(_currentPath); });
            shell.Enabled = shellAvailable;

            ToolStripMenuItem cut = MakeItem(L.T("Cut", "剪切"), "cut", delegate { CopySelected(true); });
            SetShortcut(cut, "Ctrl+X");
            ToolStripMenuItem copy = MakeItem(L.T("Copy", "复制"), "copy", delegate { CopySelected(false); });
            SetShortcut(copy, "Ctrl+C");
            ToolStripMenuItem delete = MakeItem(L.T("Delete", "删除"), "delete", delegate { DeleteSelected(); });
            SetShortcut(delete, "Delete");
            ToolStripMenuItem rename = MakeItem(L.T("Rename", "重命名"), "rename", delegate { BeginRenameSelected(); });
            rename.Enabled = single;
            SetShortcut(rename, "F2");
            ToolStripMenuItem properties = MakeItem(L.T("Properties", "属性"), "properties", delegate { FileOps.ShowProperties(first.FullPath); });
            properties.Enabled = single;
            ToolStripMenuItem copyPath = MakeItem(L.T("Copy path", "复制路径"), "copyPath", delegate { CopySelectedPaths(); });
            ToolStripMenuItem refresh = MakeItem(L.T("Refresh", "刷新"), "refresh", delegate { Reload(); });
            SetShortcut(refresh, "F5");

            List<ToolStripItem> items = new List<ToolStripItem>();
            items.Add(open);
            items.Add(openWith);
            items.Add(reveal);
            items.Add(shell);
            AddTerminalItem(items, _currentPath, shellAvailable);
            items.Add(new ToolStripSeparator());
            items.Add(cut);
            items.Add(copy);
            items.Add(new ToolStripSeparator());
            items.Add(delete);
            items.Add(rename);
            items.Add(properties);
            items.Add(new ToolStripSeparator());
            items.Add(copyPath);
            items.Add(refresh);

            ContextMenuStrip menu = BuildMenu(items.ToArray());
            menu.Show(this, position);
        }

        // "Open in Terminal": Windows Terminal when installed, otherwise
        // PowerShell 7 in its own window. Only offered when either exists.
        private void AddTerminalItem(List<ToolStripItem> items, string path, bool enabled)
        {
            if (!FileOps.TerminalAvailable) return;
            ToolStripMenuItem terminal = MakeItem(L.T("Open in Terminal", "在终端中打开"), "terminal",
                delegate { FileOps.OpenTerminal(path); });
            terminal.Enabled = enabled;
            items.Add(terminal);
        }

        private void ShowWorkspaceMenu(WorkspaceState workspace, Point position)
        {
            ToolStripMenuItem open = MakeItem(L.T("Open", "打开"), "open", delegate { ActivateWorkspace(workspace); });
            ToolStripMenuItem reveal = MakeItem(L.T("Show in Explorer", "在资源管理器中显示"), "reveal", delegate { RevealInExplorer(workspace.Path); });
            ToolStripMenuItem shell = MakeItem(L.T("Open in Windows PowerShell", "在 Windows PowerShell 中打开"), "powershell", delegate { FileOps.OpenPowerShell(workspace.Path); });
            ToolStripMenuItem copy = MakeItem(L.T("Copy path", "复制路径"), "copyPath", delegate
            {
                try
                {
                    Clipboard.SetText(workspace.Path);
                    ShowToast(L.T("Path copied", "已复制路径"));
                }
                catch
                {
                    ShowToast(L.T("Copy failed", "复制失败"));
                }
            });
            ToolStripMenuItem remove = MakeItem(L.T("Remove from Workspaces", "从工作区移除"), "delete", delegate { RemoveWorkspace(workspace); });
            List<ToolStripItem> items = new List<ToolStripItem>();
            items.Add(open);
            items.Add(reveal);
            items.Add(shell);
            AddTerminalItem(items, workspace.Path, true);
            items.Add(copy);
            items.Add(new ToolStripSeparator());
            items.Add(remove);
            ContextMenuStrip menu = BuildMenu(items.ToArray());
            menu.Show(this, position);
        }

        private void ShowBackgroundMenu(Point position)
        {
            List<ToolStripItem> items = new List<ToolStripItem>();
            if (_currentPath != null)
            {
                ToolStripMenuItem paste = MakeItem(L.T("Paste", "粘贴"), "paste", delegate { PasteItems(); });
                paste.Enabled = FileOps.ClipboardHasFiles();
                SetShortcut(paste, "Ctrl+V");
                items.Add(paste);
                items.Add(MakeItem(L.T("New Folder", "新建文件夹"), "newFolder", delegate { NewFolderHere(); }));
                items.Add(new ToolStripSeparator());
            }
            ToolStripMenuItem refresh = MakeItem(L.T("Refresh", "刷新"), "refresh", delegate { Reload(); });
            SetShortcut(refresh, "F5");
            items.Add(refresh);
            if (_currentPath != null)
            {
                items.Add(MakeItem(L.T("Open in Explorer", "在资源管理器中打开"), "reveal", delegate { RevealInExplorer(_currentPath); }));
                items.Add(MakeItem(L.T("Open in Windows PowerShell", "在 Windows PowerShell 中打开"), "powershell", delegate { FileOps.OpenPowerShell(_currentPath); }));
                AddTerminalItem(items, _currentPath, true);
                items.Add(MakeItem(L.T("Copy current path", "复制当前路径"), "copyPath", delegate { CopyAddress(); }));
                items.Add(new ToolStripSeparator());
            }
            items.Add(MakeItem(_showHidden ? L.T("Hide hidden files", "隐藏隐藏文件") : L.T("Show hidden files", "显示隐藏文件"), "hidden", delegate
            {
                _showHidden = !_showHidden;
                _state.ShowHidden = _showHidden;
                SaveSoon();
                Reload();
            }));
            items.Add(MakeItem(L.T("Open Workspace…", "打开工作区…"), "workspace", delegate { OpenWorkspacePicker(); }));
            ContextMenuStrip menu = BuildMenu(items.ToArray());
            menu.Show(this, position);
        }

        private ToolStripMenuItem MakeItem(string text, EventHandler handler)
        {
            return MakeItem(text, null, handler);
        }

        private ToolStripMenuItem MakeItem(string text, string icon, EventHandler handler)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Font = Theme.MenuFont;
            item.Padding = new Padding(Px(10), Px(5), Px(14), Px(5));
            item.ShowShortcutKeys = true;
            item.ImageAlign = ContentAlignment.MiddleLeft;
            item.TextAlign = ContentAlignment.MiddleLeft;
            item.ImageScaling = ToolStripItemImageScaling.None;
            if (!string.IsNullOrEmpty(icon)) item.Image = GetMenuIcon(icon);
            if (handler != null) item.Click += handler;
            return item;
        }

        private void SetShortcut(ToolStripMenuItem item, string shortcut)
        {
            item.ShortcutKeyDisplayString = shortcut;
            item.ShowShortcutKeys = true;
        }

        private Image GetMenuIcon(string kind)
        {
            string glyph;
            if (!MenuGlyphs.TryGetValue(kind, out glyph)) return null;
            int size = Math.Max(12, Px(18));
            string key = kind + "@" + size;
            Image cached;
            if (_menuIcons.TryGetValue(key, out cached)) return cached;

            Bitmap bitmap = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            // Symbol fonts place every glyph at its own offset and size, which
            // left icons off-centre next to their text. Render the glyph on a
            // large probe, then scale its actual ink into the centre of the cell.
            using (Bitmap probe = new Bitmap(size * 4, size * 4, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (Graphics probeGraphics = Graphics.FromImage(probe))
                {
                    probeGraphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    using (SolidBrush brush = new SolidBrush(Color.FromArgb(60, 60, 66)))
                    using (StringFormat format = new StringFormat())
                    {
                        format.Alignment = StringAlignment.Center;
                        format.LineAlignment = StringAlignment.Center;
                        probeGraphics.DrawString(glyph, Theme.GlyphFont(96f), brush,
                            new RectangleF(0f, 0f, probe.Width, probe.Height), format);
                    }
                }
                Rectangle ink = FindInkBounds(probe);
                if (ink.Width > 0 && ink.Height > 0)
                {
                    // The longer side of every icon gets the same length, so the
                    // set has one visual weight.
                    float target = size * 0.68f;
                    float scale = Math.Min(target / ink.Width, target / ink.Height);
                    int width = Math.Max(1, (int)Math.Round(ink.Width * scale));
                    int height = Math.Max(1, (int)Math.Round(ink.Height * scale));
                    using (Graphics g = Graphics.FromImage(bitmap))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        // The text labels are nudged down in the renderer; drop
                        // the icons by the same amount so the pair lines up.
                        g.DrawImage(probe,
                            new Rectangle((size - width) / 2, (size - height) / 2 + Px(1), width, height),
                            ink, GraphicsUnit.Pixel);
                    }
                }
            }
            _menuIcons[key] = bitmap;
            return bitmap;
        }

        private static Rectangle FindInkBounds(Bitmap bitmap)
        {
            int left = bitmap.Width;
            int top = bitmap.Height;
            int right = -1;
            int bottom = -1;
            for (int y = 0; y < bitmap.Height; y++)
            {
                for (int x = 0; x < bitmap.Width; x++)
                {
                    if (bitmap.GetPixel(x, y).A > 24)
                    {
                        if (x < left) left = x;
                        if (x > right) right = x;
                        if (y < top) top = y;
                        if (y > bottom) bottom = y;
                    }
                }
            }
            if (right < left || bottom < top) return Rectangle.Empty;
            return Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
        }

        private ContextMenuStrip BuildMenu(ToolStripItem[] items)
        {
            ContextMenuStrip menu = new MacContextMenuStrip();
            menu.Renderer = new MacMenuRenderer(delegate { return S; });
            menu.Font = Theme.MenuFont;
            menu.ShowImageMargin = true;
            menu.ShowCheckMargin = false;
            menu.ImageScalingSize = new Size(Px(18), Px(18));
            menu.Padding = new Padding(Px(7), Px(7), Px(7), Px(7));
            menu.MinimumSize = new Size(Px(240), 0);
            menu.DropShadowEnabled = true;
            menu.BackColor = Color.White;
            menu.Opacity = 1.0;
            menu.AllowTransparency = false;
            menu.Items.AddRange(items);
            // Menus are built per click. Release the window once it has closed;
            // disposing synchronously inside Closed would run while the drop-down
            // is still tearing down.
            menu.Closed += delegate
            {
                ContextMenuStrip closing = menu;
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        try { closing.Dispose(); } catch { }
                    }));
                }
                catch
                {
                }
            };
            StyleMenu(menu);
            return menu;
        }

        private void StyleMenu(ContextMenuStrip menu)
        {
            menu.Opened += delegate
            {
                ApplyMenuRegion(menu);
                Native.MakeOpaque(menu.Handle);
            };
            menu.SizeChanged += delegate { ApplyMenuRegion(menu); };
            menu.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(Color.FromArgb(205, 207, 214), 1f))
                using (GraphicsPath path = Theme.Round(
                    new RectangleF(0.5f, 0.5f, menu.Width - 1.5f, menu.Height - 1.5f), 10f * S))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            };
        }

        private void ApplyMenuRegion(ContextMenuStrip menu)
        {
            if (menu == null || menu.Width <= 0 || menu.Height <= 0) return;
            try
            {
                using (GraphicsPath path = Theme.Round(
                    new Rectangle(0, 0, menu.Width, menu.Height), 10f * S))
                {
                    Region old = menu.Region;
                    menu.Region = new Region(path);
                    if (old != null) old.Dispose();
                }
            }
            catch
            {
            }
        }

        private void ShowToast(string message)
        {
            _toast = message;
            _toastUntil = DateTime.Now.AddMilliseconds(1850);
            if (_toastTimer != null)
            {
                _toastTimer.Stop();
                _toastTimer.Start();
            }
            Invalidate();
        }

        private void ToastTimerTick(object sender, EventArgs e)
        {
            _toastTimer.Stop();
            _toast = null;
            Invalidate();
        }

        private void LoadingTimerTick(object sender, EventArgs e)
        {
            if (!_loading)
            {
                _loadingTimer.Stop();
                return;
            }
            _spinnerAngle = (_spinnerAngle + 18) % 360;
            if (_listRect.Width > 0) Invalidate(Rectangle.Round(_listRect));
        }

        private float S
        {
            get
            {
                if (_scale <= 0.1f) UpdateScale();
                return _scale;
            }
        }

        private void UpdateScale()
        {
            float scale = 0f;
            if (IsHandleCreated)
            {
                uint dpi = Native.GetDpiForWindow(Handle);
                if (dpi > 0) scale = dpi / 96f;
            }
            if (scale <= 0.1f) scale = DeviceDpi / 96f;
            if (scale <= 0.1f) scale = 1f;
            _scale = scale;
        }

        private int Px(float value)
        {
            return (int)Math.Round(value * S);
        }

        private static bool InRect(RectangleF rect, Point point)
        {
            return point.X >= rect.Left && point.X <= rect.Right &&
                   point.Y >= rect.Top && point.Y <= rect.Bottom;
        }
    }
}