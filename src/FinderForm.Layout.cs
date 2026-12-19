using System;
using System.Drawing;
using System.Windows.Forms;

namespace LiteFinder
{
    public partial class FinderForm
    {
        private void EnsureLayout()
        {
            if (_layoutDirty) RecalcLayout();
        }

        private void RecalcLayout()
        {
            _layoutDirty = false;
            int width = ClientSize.Width;
            int height = ClientSize.Height;
            if (width <= 0 || height <= 0) return;
            float s = S;

            float sidebarWidth = 236f * s;
            _sidebarRect = new RectangleF(0, 0, sidebarWidth, height);
            _toolbarRect = new RectangleF(sidebarWidth, 0, width - sidebarWidth, 58f * s);
            _headerRect = new RectangleF(sidebarWidth, 58f * s, width - sidebarWidth, 30f * s);
            _statusRect = new RectangleF(sidebarWidth, height - 28f * s, width - sidebarWidth, 28f * s);
            _listRect = new RectangleF(sidebarWidth, _headerRect.Bottom, width - sidebarWidth,
                Math.Max(0, _statusRect.Top - _headerRect.Bottom));

            float trafficSize = 13f * s;
            float trafficGap = 8f * s;
            float trafficTotal = trafficSize * 3f + trafficGap * 2f;
            float trafficStart = width - 18f * s - trafficTotal;
            _traffic = new RectangleF[3];
            for (int i = 0; i < 3; i++)
            {
                _traffic[i] = new RectangleF(trafficStart + i * (trafficSize + trafficGap),
                    22f * s, trafficSize, trafficSize);
            }

            float left = sidebarWidth;
            _logoRect = new RectangleF(12f * s, 12f * s, 30f * s, 30f * s);
            _openRect = new RectangleF(50f * s, 12f * s, sidebarWidth - 62f * s, 30f * s);
            _backRect = new RectangleF(left + 18f * s, 14f * s, 30f * s, 30f * s);
            _forwardRect = new RectangleF(left + 52f * s, 14f * s, 30f * s, 30f * s);
            _upRect = new RectangleF(left + 86f * s, 14f * s, 30f * s, 30f * s);

            float addressX = left + 126f * s;
            float addressRight = trafficStart - 120f * s;
            float addressAvailable = Math.Max(80f * s, addressRight - addressX);
            // The address bar takes a fixed share of the window width, so it
            // scales with the window instead of keeping one size. It never
            // reaches the window buttons: the space left next to it stays a
            // plain title area for dragging and double-click maximizing, and
            // long paths are shortened with an ellipsis.
            float addressWidth = Math.Min(addressAvailable, Math.Max(240f * s, width * 0.4f));
            _addressRect = new RectangleF(addressX, 13f * s, addressWidth, 32f * s);
            _addressIconRect = new RectangleF(addressX + 10f * s, 13f * s + 8f * s, 16f * s, 16f * s);
            _copyRect = new RectangleF(_addressRect.Right - 32f * s, 15f * s, 28f * s, 28f * s);
            _shortcutRect = new RectangleF(trafficStart - 50f * s, 17f * s, 28f * s, 28f * s);
            _languageRect = new RectangleF(trafficStart - 112f * s, 17f * s, 56f * s, 28f * s);

            _plusRect = RectangleF.Empty;
            // Sidebar footer: the startup row, then the version line below it.
            _autoRowRect = new RectangleF(8f * s, height - 64f * s, sidebarWidth - 16f * s, 34f * s);
            _autoSwitchRect = new RectangleF(sidebarWidth - 54f * s, height - 56f * s, 34f * s, 20f * s);
            _versionRect = new RectangleF(20f * s, height - 28f * s, sidebarWidth - 40f * s, 22f * s);

            _sidebarRowsTop = 54f * s;
            _sidebarRowHeight = (int)Math.Round(34f * s);
            float sidebarViewportTop = _sidebarRowsTop;
            float sidebarViewportBottom = Math.Max(sidebarViewportTop, _autoRowRect.Top - 6f * s);
            float sidebarViewportHeight = sidebarViewportBottom - sidebarViewportTop;
            int totalWorkspaceHeight = _workspaces.Count * _sidebarRowHeight;
            _sidebarMaxScroll = Math.Max(0, (int)Math.Ceiling(totalWorkspaceHeight - sidebarViewportHeight));
            if (_sidebarScroll < 0) _sidebarScroll = 0;
            if (_sidebarScroll > _sidebarMaxScroll) _sidebarScroll = _sidebarMaxScroll;
            _sidebarRowRects = new RectangleF[_workspaces.Count];
            for (int i = 0; i < _workspaces.Count; i++)
            {
                _sidebarRowRects[i] = new RectangleF(8f * s,
                    _sidebarRowsTop + i * _sidebarRowHeight - _sidebarScroll,
                    sidebarWidth - 16f * s, _sidebarRowHeight);
            }
            _hasSidebarScrollbar = _sidebarMaxScroll > 0 && sidebarViewportHeight > 20f * s;
            if (_hasSidebarScrollbar)
            {
                _sidebarScrollTrack = new RectangleF(sidebarWidth - 10f * s, sidebarViewportTop + 2f * s,
                    5f * s, sidebarViewportHeight - 4f * s);
                float thumbHeight = Math.Max(26f * s,
                    _sidebarScrollTrack.Height * sidebarViewportHeight / totalWorkspaceHeight);
                float travel = _sidebarScrollTrack.Height - thumbHeight;
                float ratio = _sidebarMaxScroll == 0 ? 0 : (float)_sidebarScroll / _sidebarMaxScroll;
                _sidebarScrollThumb = new RectangleF(_sidebarScrollTrack.X,
                    _sidebarScrollTrack.Y + travel * ratio, _sidebarScrollTrack.Width, thumbHeight);
            }
            else
            {
                _sidebarScrollTrack = RectangleF.Empty;
                _sidebarScrollThumb = RectangleF.Empty;
            }

            _rowHeight = Math.Max(1, (int)Math.Round(30f * s));
            float contentRight = width - 18f * s;
            float sizeWidth = 92f * s;
            float typeWidth = 122f * s;
            float dateWidth = 176f * s;
            _sizeRight = contentRight;
            _sizeX = _sizeRight - sizeWidth;
            _typeX = _sizeX - typeWidth;
            _dateX = _typeX - dateWidth;
            _nameX = sidebarWidth + 44f * s;
            _nameRight = _dateX - 12f * s;
            if (_nameRight < _nameX + 20f * s)
            {
                _nameRight = _nameX + 20f * s;
            }

            _scrollTrackRect = new RectangleF(width - 12f * s, _listRect.Y + 4f * s, 6f * s,
                Math.Max(0, _listRect.Height - 8f * s));
            _maxScroll = Math.Max(0, _items.Count * _rowHeight - (int)_listRect.Height);
            if (_scroll < 0) _scroll = 0;
            if (_scroll > _maxScroll) _scroll = _maxScroll;
            _hasScrollbar = _maxScroll > 0 && _scrollTrackRect.Height > 20f * s;
            if (_hasScrollbar)
            {
                float trackHeight = _scrollTrackRect.Height;
                float contentHeight = _items.Count * _rowHeight;
                float thumbHeight = Math.Max(28f * s, trackHeight * trackHeight / contentHeight);
                float travel = trackHeight - thumbHeight;
                float ratio = _maxScroll == 0 ? 0 : (float)_scroll / _maxScroll;
                _scrollThumbRect = new RectangleF(_scrollTrackRect.X, _scrollTrackRect.Y + travel * ratio,
                    _scrollTrackRect.Width, thumbHeight);
            }
            else
            {
                _scrollThumbRect = RectangleF.Empty;
            }

            float listCenterX = _sidebarRect.Right + (width - sidebarWidth) / 2f;
            float listCenterY = _toolbarRect.Bottom + (height - _toolbarRect.Bottom) / 2f;
            _welcomeButtonRect = new RectangleF(listCenterX - 72f * s, listCenterY + 44f * s, 144f * s, 34f * s);
            _emptyButtonRect = new RectangleF(listCenterX - 52f * s, listCenterY + 54f * s, 104f * s, 32f * s);

            if (_addressEdit != null)
            {
                _addressEdit.Bounds = AddressEditBounds();
            }
            LayoutRenameEditor();
        }

        private void UpdateRegion()
        {
            if (!IsHandleCreated) return;
            if (WindowState != FormWindowState.Normal)
            {
                Region previous = Region;
                Region = null;
                if (previous != null) previous.Dispose();
                return;
            }
            int width = Width;
            int height = Height;
            if (width <= 0 || height <= 0) return;
            using (System.Drawing.Drawing2D.GraphicsPath path =
                Theme.Round(new Rectangle(0, 0, width, height), 12f * S))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _layoutDirty = true;
            UpdateRegion();
            if (_ready) SaveSoon();
            Invalidate();
        }

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);
            if (_ready) SaveSoon();
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            UpdateScale();
            MinimumSize = new Size(Px(900), Px(560));
            ApplyEditFonts();
            _layoutDirty = true;
            UpdateRegion();
            Invalidate();
            Trace.Write("dpi changed -> " + S);
        }

        private int IndexAt(Point point)
        {
            if (!InRect(_listRect, point)) return -1;
            if (_rowHeight <= 0) return -1;
            int index = (int)Math.Floor((point.Y - _listRect.Y + _scroll) / (double)_rowHeight);
            if (index < 0 || index >= _items.Count) return -1;
            return index;
        }

        private int SidebarIndexAt(Point point)
        {
            if (point.X < _sidebarRect.Left || point.X > _sidebarRect.Right) return -1;
            float footerTop = _autoRowRect.Top - 6f * S;
            if (point.Y < _sidebarRowsTop || point.Y >= footerTop) return -1;
            for (int i = 0; i < _sidebarRowRects.Length; i++)
            {
                if (InRect(_sidebarRowRects[i], point)) return i;
            }
            return -1;
        }

        private int TrafficAt(Point point)
        {
            for (int i = 0; i < _traffic.Length; i++)
            {
                if (InRect(_traffic[i], point)) return i;
            }
            return -1;
        }

        private int HeaderColumnAt(Point point)
        {
            if (!InRect(_headerRect, point)) return -1;
            float x = point.X;
            if (x < _dateX) return 0;
            if (x < _typeX) return 1;
            if (x < _sizeX) return 2;
            return 3;
        }

        private bool InCaption(Point point)
        {
            if (point.Y < 0 || point.Y > _toolbarRect.Bottom) return false;
            if (point.X < _sidebarRect.Right)
            {
                if (TrafficAt(point) >= 0) return false;
                if (InRect(_logoRect, point)) return false;
                if (InRect(_openRect, point)) return false;
                return point.Y < 52f * S;
            }
            if (InRect(_shortcutRect, point)) return false;
            if (InRect(_languageRect, point)) return false;
            if (InRect(_backRect, point)) return false;
            if (InRect(_forwardRect, point)) return false;
            if (InRect(_upRect, point)) return false;
            if (InRect(_addressRect, point)) return false;
            if (InRect(_copyRect, point)) return false;
            return true;
        }

        private void ScrollBy(int delta)
        {
            if (_maxScroll <= 0)
            {
                if (_scroll != 0)
                {
                    _scroll = 0;
                    RecalcLayout();
                    Invalidate();
                }
                return;
            }
            int next = _scroll + delta;
            if (next < 0) next = 0;
            if (next > _maxScroll) next = _maxScroll;
            if (next == _scroll) return;
            _scroll = next;
            RecalcLayout();
            Invalidate();
        }

        private void EnsureRowVisible(int index)
        {
            if (index < 0 || _rowHeight <= 0) return;
            int top = index * _rowHeight;
            int bottom = top + _rowHeight;
            int viewHeight = (int)_listRect.Height;
            if (top < _scroll) _scroll = top;
            else if (bottom > _scroll + viewHeight) _scroll = bottom - viewHeight;
            RecalcLayout();
        }

        private void EnsureWorkspaceVisible(string workspacePath)
        {
            if (string.IsNullOrEmpty(workspacePath) || _sidebarRowHeight <= 0) return;
            _layoutDirty = true;
            RecalcLayout();
            for (int i = 0; i < _workspaces.Count; i++)
            {
                if (!string.Equals(_workspaces[i].Path, workspacePath, StringComparison.OrdinalIgnoreCase)) continue;
                int viewHeight = Math.Max(0, (int)(_autoRowRect.Top - 6f * S - _sidebarRowsTop));
                int top = i * _sidebarRowHeight;
                int bottom = top + _sidebarRowHeight;
                if (top < _sidebarScroll) _sidebarScroll = top;
                else if (bottom > _sidebarScroll + viewHeight) _sidebarScroll = bottom - viewHeight;
                if (_sidebarScroll < 0) _sidebarScroll = 0;
                if (_sidebarScroll > _sidebarMaxScroll) _sidebarScroll = _sidebarMaxScroll;
                RecalcLayout();
                Invalidate();
                return;
            }
        }

        private void ScrollSidebarBy(int delta)
        {
            int next = _sidebarScroll + delta;
            if (next < 0) next = 0;
            if (next > _sidebarMaxScroll) next = _sidebarMaxScroll;
            if (next == _sidebarScroll) return;
            _sidebarScroll = next;
            RecalcLayout();
            Invalidate();
        }
    }
}