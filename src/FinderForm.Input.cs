using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LiteFinder
{
    public partial class FinderForm
    {
        private int _pressedSidebar = -1;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == (int)Native.RestoreMessage)
            {
                try
                {
                    BeginInvoke(new Action(delegate { ShowFromTray(); }));
                }
                catch
                {
                }
                return;
            }
            if (m.Msg == Native.WM_GETMINMAXINFO)
            {
                base.WndProc(ref m);
                ConstrainMaximizeToWorkArea(ref m);
                return;
            }
            if (m.Msg == Native.WM_DISPLAYCHANGE)
            {
                base.WndProc(ref m);
                try
                {
                    BeginInvoke(new Action(EnsureWindowOnScreen));
                }
                catch
                {
                }
                return;
            }
            if (m.Msg == Native.WM_NCHITTEST && WindowState == FormWindowState.Normal)
            {
                base.WndProc(ref m);
                if ((int)m.Result == 1)
                {
                    int x = (short)((long)m.LParam & 0xFFFF);
                    int y = (short)(((long)m.LParam >> 16) & 0xFFFF);
                    Point point = PointToClient(new Point(x, y));
                    int edge = Math.Max(5, Px(6));
                    bool left = point.X <= edge;
                    bool right = point.X >= ClientSize.Width - edge;
                    bool top = point.Y <= edge;
                    bool bottom = point.Y >= ClientSize.Height - edge;
                    int result = 0;
                    if (top && left) result = Native.HTTOPLEFT;
                    else if (top && right) result = Native.HTTOPRIGHT;
                    else if (bottom && left) result = Native.HTBOTTOMLEFT;
                    else if (bottom && right) result = Native.HTBOTTOMRIGHT;
                    else if (left) result = Native.HTLEFT;
                    else if (right) result = Native.HTRIGHT;
                    else if (top) result = Native.HTTOP;
                    else if (bottom) result = Native.HTBOTTOM;
                    if (result != 0)
                    {
                        m.Result = (IntPtr)result;
                    }
                }
                return;
            }
            base.WndProc(ref m);
        }

        // WM_GETMINMAXINFO reports the maximized position relative to the
        // top-left of the monitor being maximized, not to the virtual desktop.
        // Passing absolute coordinates (WinForms does this for MaximizedBounds)
        // shifts the window by the monitor origin a second time, which hides it
        // completely on any monitor whose origin is not (0, 0).
        private void ConstrainMaximizeToWorkArea(ref Message m)
        {
            try
            {
                Native.MONITORINFO info;
                if (!IsHandleCreated || !Native.TryGetMonitorInfo(
                        Native.MonitorFromWindow(Handle, Native.MonitorDefaultToNearest), out info))
                {
                    return;
                }
                Native.MINMAXINFO mmi = (Native.MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(Native.MINMAXINFO));
                mmi.ptMaxPosition.X = info.rcWork.Left - info.rcMonitor.Left;
                mmi.ptMaxPosition.Y = info.rcWork.Top - info.rcMonitor.Top;
                mmi.ptMaxSize.X = info.rcWork.Right - info.rcWork.Left;
                mmi.ptMaxSize.Y = info.rcWork.Bottom - info.rcWork.Top;
                Marshal.StructureToPtr(mmi, m.LParam, false);
            }
            catch (Exception ex)
            {
                Trace.Write("minmax: " + ex.Message);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            EnsureLayout();
            if (_renaming) CancelRename();
            // Finish the inline address editor before taking focus, so that no
            // LostFocus handler runs nested inside this click. A click on the
            // address bar itself simply starts a new edit below.
            if (_addressEditing) EndAddressEdit(false);
            Focus();

            if (e.Button == MouseButtons.Right)
            {
                ShowContextAt(e.Location);
                return;
            }
            if (e.Button != MouseButtons.Left) return;

            int traffic = TrafficAt(e.Location);
            if (traffic >= 0)
            {
                _trafficPressed = traffic;
                return;
            }

            if (InRect(_logoRect, e.Location)) { _pressed = "logo"; return; }
            if (InRect(_openRect, e.Location)) { _pressed = "open"; return; }
            if (InRect(_shortcutRect, e.Location)) { _pressed = "shortcuts"; return; }
            if (InRect(_languageRect, e.Location)) { _pressed = "lang"; return; }
            if (InRect(_backRect, e.Location) && _historyIndex > 0) { _pressed = "back"; return; }
            if (InRect(_forwardRect, e.Location) && _historyIndex >= 0 && _historyIndex < _history.Count - 1)
            {
                _pressed = "forward";
                return;
            }
            if (InRect(_upRect, e.Location) && !string.IsNullOrEmpty(_currentPath)) { _pressed = "up"; return; }
            if (InRect(_copyRect, e.Location)) { _pressed = "copy"; return; }
            if (InRect(_addressRect, e.Location))
            {
                if (_addressEditing)
                {
                    _addressEdit.Focus();
                    return;
                }
                BeginAddressEdit();
                return;
            }
            if (InRect(_autoRowRect, e.Location)) { _pressed = "auto"; return; }
            if (InRect(_versionRect, e.Location)) { _pressed = "version"; return; }
            if (_hasSidebarScrollbar && InRect(_sidebarScrollTrack, e.Location))
            {
                if (!InRect(_sidebarScrollThumb, e.Location))
                {
                    ScrollSidebarBy(e.Location.Y < _sidebarScrollThumb.Y ? -_sidebarRowHeight * 5 : _sidebarRowHeight * 5);
                }
                return;
            }

            int sidebar = SidebarIndexAt(e.Location);
            if (sidebar >= 0)
            {
                _pressedSidebar = sidebar;
                return;
            }

            if (string.IsNullOrEmpty(_currentPath) && InRect(_welcomeButtonRect, e.Location))
            {
                _pressed = "welcome";
                return;
            }
            if (_loadError != null && InRect(_emptyButtonRect, e.Location))
            {
                _pressed = "retry";
                return;
            }

            if (_hasScrollbar && InRect(_scrollThumbRect, e.Location))
            {
                _scrollbarDragging = true;
                _scrollbarDragStartY = e.Location.Y;
                _scrollbarDragStartScroll = _scroll;
                Capture = true;
                return;
            }
            if (_hasScrollbar && InRect(_scrollTrackRect, e.Location))
            {
                PageScroll(e.Location.Y < _scrollThumbRect.Y ? -1 : 1);
                return;
            }

            int header = HeaderColumnAt(e.Location);
            if (header >= 0 && _currentPath != null)
            {
                SortBy(header == 0 ? "name" : header == 1 ? "date" : header == 2 ? "type" : "size");
                return;
            }

            if (_currentPath != null && InRect(_listRect, e.Location))
            {
                int row = IndexAt(e.Location);
                if (row >= 0)
                {
                    SelectRow(row, ModifierKeys);
                }
                else
                {
                    if (_selected.Count > 0)
                    {
                        _selected.Clear();
                        _anchor = -1;
                    }
                    Invalidate();
                }
                return;
            }

            if (InCaption(e.Location))
            {
                _dragPending = true;
                _dragStart = e.Location;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            EnsureLayout();

            if (_trafficPressed >= 0)
            {
                int trafficButton = _trafficPressed;
                _trafficPressed = -1;
                int over = TrafficAt(e.Location);
                if (trafficButton == 0 && over == 0) WindowState = FormWindowState.Minimized;
                else if (trafficButton == 1 && over == 1) ToggleMaximize();
                else if (trafficButton == 2 && over == 2) HideToTray();
                Invalidate();
                return;
            }

            string pressed = _pressed;
            _pressed = null;
            if (pressed != null)
            {
                if (pressed == "logo" && InRect(_logoRect, e.Location)) OpenWorkspacePicker();
                else if (pressed == "open" && InRect(_openRect, e.Location)) OpenWorkspacePicker();
                else if (pressed == "shortcuts" && InRect(_shortcutRect, e.Location)) ShowShortcutHelp();
                else if (pressed == "lang" && InRect(_languageRect, e.Location)) ToggleLanguage();
                else if (pressed == "back" && InRect(_backRect, e.Location)) GoBack();
                else if (pressed == "forward" && InRect(_forwardRect, e.Location)) GoForward();
                else if (pressed == "up" && InRect(_upRect, e.Location)) GoUp();
                else if (pressed == "copy" && InRect(_copyRect, e.Location)) CopyAddress();
                else if (pressed == "auto" && InRect(_autoRowRect, e.Location)) ToggleAutoStart();
                else if (pressed == "version" && InRect(_versionRect, e.Location)) OpenReleases();
                else if (pressed == "welcome" && InRect(_welcomeButtonRect, e.Location)) OpenWorkspacePicker();
                else if (pressed == "retry" && InRect(_emptyButtonRect, e.Location)) Reload();
            }

            if (_pressedSidebar >= 0)
            {
                int index = _pressedSidebar;
                _pressedSidebar = -1;
                if (index < _workspaces.Count)
                {
                    RectangleF rect = index < _sidebarRowRects.Length
                        ? _sidebarRowRects[index]
                        : RectangleF.Empty;
                    if (rect.IsEmpty || InRect(rect, e.Location)) ActivateWorkspace(_workspaces[index]);
                }
            }

            if (_scrollbarDragging)
            {
                _scrollbarDragging = false;
                Capture = false;
            }
            _dragPending = false;
            Invalidate();
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            EnsureLayout();
            if (InCaption(e.Location))
            {
                ToggleMaximize();
                return;
            }
            if (_currentPath != null && InRect(_listRect, e.Location) && !_loading && _loadError == null)
            {
                int row = IndexAt(e.Location);
                if (row >= 0) OpenItem(_items[row]);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            EnsureLayout();

            if (_dragPending && e.Button == MouseButtons.Left)
            {
                int dx = Math.Abs(e.X - _dragStart.X);
                int dy = Math.Abs(e.Y - _dragStart.Y);
                int threshold = Math.Max(4, Px(4));
                if (dx > threshold || dy > threshold)
                {
                    _dragPending = false;
                    // The move loop inside DefWindowProc swallows the mouse-up,
                    // so nothing may stay in a pressed or captured state after it.
                    _pressed = null;
                    _trafficPressed = -1;
                    _pressedSidebar = -1;
                    _scrollbarDragging = false;
                    Capture = false;
                    if ((MouseButtons & MouseButtons.Left) == MouseButtons.Left)
                    {
                        Trace.Write("window drag begin");
                        try
                        {
                            Native.ReleaseCapture();
                            Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN,
                                (IntPtr)Native.HTCAPTION, IntPtr.Zero);
                        }
                        finally
                        {
                        }
                        Trace.Write("window drag end");
                        Invalidate();
                    }
                    return;
                }
            }

            if (_scrollbarDragging)
            {
                float travel = _scrollTrackRect.Height - _scrollThumbRect.Height;
                if (travel > 0f)
                {
                    float delta = (e.Y - _scrollbarDragStartY) * _maxScroll / travel;
                    int next = (int)Math.Round(_scrollbarDragStartScroll + delta);
                    if (next < 0) next = 0;
                    if (next > _maxScroll) next = _maxScroll;
                    if (next != _scroll)
                    {
                        _scroll = next;
                        RecalcLayout();
                        Invalidate();
                    }
                }
                return;
            }

            UpdateHover(e.Location);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            bool changed = _hot != null || _hoverSidebar >= 0 || _hoverRow >= 0 ||
                           _hoverHeader >= 0 || _trafficHover >= 0;
            _hot = null;
            _hoverSidebar = -1;
            _hoverRow = -1;
            _hoverHeader = -1;
            _trafficHover = -1;
            _pressed = null;
            _toolTipKey = null;
            try { _toolTip.Hide(this); } catch { }
            if (changed) Invalidate();
            if (!_scrollbarDragging) _dragPending = false;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            EnsureLayout();
            if (_renaming) CancelRename();
            if (InRect(_sidebarRect, e.Location) && _sidebarMaxScroll > 0)
            {
                int steps = e.Delta / 120;
                if (steps == 0) steps = e.Delta > 0 ? 1 : -1;
                ScrollSidebarBy(-steps * _sidebarRowHeight * 3);
                UpdateHover(e.Location);
                return;
            }
            if (_currentPath == null) return;
            Point point = e.Location;
            if (!InRect(_listRect, point)) return;
            int listSteps = e.Delta / 120;
            if (listSteps == 0) listSteps = e.Delta > 0 ? 1 : -1;
            ScrollBy(-listSteps * _rowHeight * 3);
        }

        private void UpdateHover(Point point)
        {
            string oldHot = _hot;
            int oldSidebar = _hoverSidebar;
            int oldRow = _hoverRow;
            int oldHeader = _hoverHeader;
            int oldTraffic = _trafficHover;

            string hot = null;
            int sidebar = -1;
            int row = -1;
            int header = -1;
            int traffic = TrafficAt(point);

            if (traffic >= 0) hot = "traffic" + traffic;
            else if (InRect(_logoRect, point)) hot = "logo";
            else if (InRect(_openRect, point)) hot = "open";
            else if (InRect(_shortcutRect, point)) hot = "shortcuts";
            else if (InRect(_languageRect, point)) hot = "lang";
            else if (InRect(_backRect, point)) hot = "back";
            else if (InRect(_forwardRect, point)) hot = "forward";
            else if (InRect(_upRect, point)) hot = "up";
            else if (InRect(_copyRect, point)) hot = "copy";
            else if (InRect(_addressRect, point)) hot = "addr";
            else if (InRect(_autoRowRect, point)) hot = "auto";
            else if (InRect(_versionRect, point)) hot = "version";
            else if (string.IsNullOrEmpty(_currentPath) && InRect(_welcomeButtonRect, point)) hot = "welcome";
            else if (_loadError != null && InRect(_emptyButtonRect, point)) hot = "retry";
            else if (_hasScrollbar && InRect(_scrollThumbRect, point)) hot = "scroll";

            if (hot == null)
            {
                sidebar = SidebarIndexAt(point);
                if (sidebar >= 0)
                {
                    // Keep row hover; the sidebar itself is clickable.
                }
                else if (_currentPath != null && InRect(_headerRect, point))
                {
                    header = HeaderColumnAt(point);
                }
                else if (_currentPath != null && InRect(_listRect, point))
                {
                    row = IndexAt(point);
                }
            }

            bool changed = hot != oldHot || sidebar != oldSidebar || row != oldRow ||
                           header != oldHeader || traffic != oldTraffic;
            _hot = hot;
            _hoverSidebar = sidebar;
            _hoverRow = row;
            _hoverHeader = header;
            _trafficHover = traffic;

            if (changed)
            {
                if (sidebar >= 0)
                {
                    string path = sidebar < _workspaces.Count ? _workspaces[sidebar].Path : null;
                    ShowTooltip(path, point, hot + "|" + sidebar);
                }
                else
                {
                    ShowTooltipForHot(hot, point, row);
                }
                Cursor = IsHandHot(hot, sidebar, header) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            else if (sidebar >= 0 && _toolTipKey == null)
            {
                string path = sidebar < _workspaces.Count ? _workspaces[sidebar].Path : null;
                ShowTooltip(path, point, "sidebar");
            }
        }

        private bool IsHandHot(string hot, int sidebar, int header)
        {
            if (sidebar >= 0) return true;
            if (header >= 0) return true;
            if (string.IsNullOrEmpty(hot)) return false;
            if (hot.StartsWith("traffic", StringComparison.Ordinal)) return true;
            if (hot == "addr" || hot == "open" || hot == "logo" || hot == "shortcuts" || hot == "lang" || hot == "back" ||
                hot == "forward" || hot == "up" || hot == "copy" || hot == "auto" || hot == "version" ||
                hot == "welcome" || hot == "retry" || hot == "scroll") return true;
            return false;
        }

        private void ShowTooltipForHot(string hot, Point point, int row)
        {
            if (string.IsNullOrEmpty(hot))
            {
                _toolTipKey = null;
                try { _toolTip.Hide(this); } catch { }
                return;
            }
            string text = null;
            if (hot == "traffic0") text = L.T("Minimize", "最小化");
            else if (hot == "traffic1") text = L.T("Maximize / Restore", "最大化 / 还原");
            else if (hot == "traffic2") text = L.T("Close to tray", "关闭（收起到右下角）");
            else if (hot == "open") text = L.T("Open Workspace (Ctrl+O)", "打开工作区（Ctrl+O）");
            else if (hot == "logo") text = L.T("LiteFinder · Open Workspace (Ctrl+O)", "轻寻 · 打开工作区（Ctrl+O）");
            else if (hot == "shortcuts") text = L.T("View keyboard shortcuts", "查看快捷键");
            else if (hot == "lang") text = L.T("Switch language", "切换语言");
            else if (hot == "back") text = L.T("Back (Alt+Left)", "后退（Alt+←）");
            else if (hot == "forward") text = L.T("Forward (Alt+Right)", "前进（Alt+→）");
            else if (hot == "copy") text = L.T("Copy current address", "复制当前地址");
            else if (hot == "up") text = L.T("Up one level (Alt+Up)", "上一级（Alt+↑）");
            else if (hot == "plus") text = L.T("Add workspace", "添加工作区");
            else if (hot == "auto") text = L.T("Launch LiteFinder at Windows sign-in", "登录 Windows 时自动启动轻寻");
            else if (hot == "version") text = string.Format(
                L.T("LiteFinder v{0} — open the releases page", "轻寻 v{0} — 打开发布页"), AppVersion());
            else if (hot == "scroll") text = L.T("Drag to scroll", "拖动滚动");
            else if (hot == "addr") text = L.T("Click to edit; Ctrl+C copies", "单击编辑地址，Ctrl+C 复制");
            else _toolTipKey = null;
            ShowTooltip(text, point, hot);
        }

        private void ShowTooltip(string text, Point point, string key)
        {
            if (string.IsNullOrEmpty(text))
            {
                _toolTipKey = null;
                try { _toolTip.Hide(this); } catch { }
                return;
            }
            if (key == _toolTipKey) return;
            _toolTipKey = key;
            try { _toolTip.Show(text, this, point.X + 14, point.Y + 22, 3200); } catch { }
        }

        private void ToggleMaximize()
        {
            if (WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Normal;
                EnsureWindowOnScreen();
            }
            else
            {
                // WM_GETMINMAXINFO supplies the work area of the monitor that
                // will host the maximized window; no MaximizedBounds needed.
                WindowState = FormWindowState.Maximized;
            }
            Trace.Write("toggle maximize -> " + WindowState + " " + Native.GetWindowRectangle(Handle));
            UpdateRegion();
            _layoutDirty = true;
            Invalidate();
        }

        private void SelectRow(int index, Keys modifiers)
        {
            if (index < 0 || index >= _items.Count) return;
            bool ctrl = (modifiers & Keys.Control) == Keys.Control;
            bool shift = (modifiers & Keys.Shift) == Keys.Shift;

            if (shift && _anchor >= 0)
            {
                _selected.Clear();
                int start = Math.Min(_anchor, index);
                int end = Math.Max(_anchor, index);
                for (int i = start; i <= end; i++) _selected.Add(i);
            }
            else if (ctrl)
            {
                if (!_selected.Add(index)) _selected.Remove(index);
                _anchor = index;
            }
            else
            {
                _selected.Clear();
                _selected.Add(index);
                _anchor = index;
            }
            EnsureRowVisible(index);
            Invalidate();
        }

        private void PageScroll(int direction)
        {
            int page = Math.Max(_rowHeight, (int)_listRect.Height - _rowHeight);
            ScrollBy(direction * page);
        }

        private void SelectAllItems()
        {
            if (_items.Count == 0) return;
            for (int i = 0; i < _items.Count; i++) _selected.Add(i);
            _anchor = 0;
            Invalidate();
        }

        private void MoveSelection(int delta)
        {
            if (_items.Count == 0) return;
            int current = -1;
            foreach (int index in _selected)
            {
                if (current < 0 || index < current) current = index;
            }
            int next;
            if (current < 0)
            {
                next = delta > 0 ? 0 : _items.Count - 1;
            }
            else
            {
                next = current + delta;
                if (next < 0) next = 0;
                if (next >= _items.Count) next = _items.Count - 1;
            }
            _selected.Clear();
            _selected.Add(next);
            _anchor = next;
            EnsureRowVisible(next);
            Invalidate();
        }

        private void MoveSelectionTo(int index)
        {
            if (_items.Count == 0) return;
            if (index < 0) index = 0;
            if (index >= _items.Count) index = _items.Count - 1;
            _selected.Clear();
            _selected.Add(index);
            _anchor = index;
            EnsureRowVisible(index);
            Invalidate();
        }

        private void OpenSelected()
        {
            if (_items.Count == 0) return;
            int index = -1;
            foreach (int value in _selected)
            {
                if (index < 0 || value < index) index = value;
            }
            if (index >= 0) OpenItem(_items[index]);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_addressEditing || _renaming)
            {
                return base.ProcessCmdKey(ref msg, keyData);
            }

            if (keyData == Keys.F2)
            {
                BeginRenameSelected();
                return true;
            }
            if (keyData == (Keys.Control | Keys.O))
            {
                OpenWorkspacePicker();
                return true;
            }
            if (keyData == (Keys.Control | Keys.L))
            {
                BeginAddressEdit();
                return true;
            }
            if (keyData == Keys.F5)
            {
                Reload();
                return true;
            }
            if (keyData == (Keys.Alt | Keys.Left))
            {
                GoBack();
                return true;
            }
            if (keyData == (Keys.Alt | Keys.Right))
            {
                GoForward();
                return true;
            }
            if (keyData == (Keys.Alt | Keys.Up))
            {
                GoUp();
                return true;
            }
            if (keyData == (Keys.Control | Keys.C))
            {
                if (_selected.Count > 0) CopySelected(false);
                else CopyAddress();
                return true;
            }
            if (keyData == (Keys.Control | Keys.X))
            {
                if (_selected.Count > 0) CopySelected(true);
                return true;
            }
            if (keyData == (Keys.Control | Keys.V))
            {
                PasteItems();
                return true;
            }
            if (keyData == Keys.Delete)
            {
                if (_selected.Count > 0) DeleteSelected();
                return true;
            }
            if (keyData == (Keys.Control | Keys.A))
            {
                SelectAllItems();
                return true;
            }
            if (keyData == Keys.Escape)
            {
                if (_selected.Count > 0)
                {
                    _selected.Clear();
                    _anchor = -1;
                    Invalidate();
                }
                return true;
            }
            if (keyData == Keys.Up)
            {
                MoveSelection(-1);
                return true;
            }
            if (keyData == Keys.Down)
            {
                MoveSelection(1);
                return true;
            }
            if (keyData == Keys.PageUp)
            {
                MoveSelection(-Math.Max(1, (int)(_listRect.Height / Math.Max(1, _rowHeight)) - 1));
                return true;
            }
            if (keyData == Keys.PageDown)
            {
                MoveSelection(Math.Max(1, (int)(_listRect.Height / Math.Max(1, _rowHeight)) - 1));
                return true;
            }
            if (keyData == Keys.Home)
            {
                MoveSelectionTo(0);
                return true;
            }
            if (keyData == Keys.End)
            {
                MoveSelectionTo(_items.Count - 1);
                return true;
            }
            if (keyData == Keys.Enter)
            {
                OpenSelected();
                return true;
            }
            if (keyData == Keys.Back)
            {
                GoUp();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}