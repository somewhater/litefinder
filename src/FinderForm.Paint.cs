using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace LiteFinder
{
    public partial class FinderForm
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            if (_layoutDirty) RecalcLayout();
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            PaintBackground(g);
            PaintContent(g);
            PaintSidebar(g);
            PaintWindowBorder(g);
            PaintToast(g);
        }

        private void PaintBackground(Graphics g)
        {
            float s = S;
            int width = ClientSize.Width;
            int height = ClientSize.Height;

            using (SolidBrush white = new SolidBrush(Theme.Content))
            {
                g.FillRectangle(white, _sidebarRect.Right, 0, width - _sidebarRect.Right, height);
            }
            using (LinearGradientBrush sidebar = new LinearGradientBrush(
                new RectangleF(0, 0, _sidebarRect.Width, height),
                Theme.SidebarTop, Theme.SidebarBottom, LinearGradientMode.Vertical))
            {
                g.FillRectangle(sidebar, _sidebarRect);
            }
            using (LinearGradientBrush toolbar = new LinearGradientBrush(
                new RectangleF(_toolbarRect.X, _toolbarRect.Y, _toolbarRect.Width, _toolbarRect.Height + 1),
                Theme.ToolbarTop, Theme.ToolbarBottom, LinearGradientMode.Vertical))
            {
                g.FillRectangle(toolbar, _toolbarRect);
            }
            if (string.IsNullOrEmpty(_currentPath))
            {
                using (SolidBrush white = new SolidBrush(Theme.Content))
                {
                    g.FillRectangle(white, _toolbarRect.X, _toolbarRect.Bottom,
                        _toolbarRect.Width, height - _toolbarRect.Bottom);
                }
            }

            using (Pen pen = new Pen(Color.FromArgb(224, 224, 229), 1f))
            {
                float x = _sidebarRect.Right - 0.5f;
                g.DrawLine(pen, x, 0, x, height);
                float y = _toolbarRect.Bottom - 0.5f;
                g.DrawLine(pen, _toolbarRect.X, y, width, y);
            }
        }

        private void PaintContent(Graphics g)
        {
            float s = S;
            PaintToolbar(g);

            if (string.IsNullOrEmpty(_currentPath))
            {
                PaintWelcome(g);
                return;
            }

            PaintHeader(g);
            PaintFileList(g);
            PaintStatusBar(g);
        }

        private void PaintToolbar(Graphics g)
        {
            float s = S;

            bool canBack = _historyIndex > 0;
            bool canForward = _historyIndex >= 0 && _historyIndex < _history.Count - 1;
            PaintNavButton(g, _backRect, true, canBack, _hot == "back", _pressed == "back");
            PaintNavButton(g, _forwardRect, false, canForward, _hot == "forward", _pressed == "forward");

            bool editing = _addressEditing;
            bool addressHot = _hot == "addr" || _hot == "addrIcon" || _hot == "copy";
            RectangleF address = _addressRect;
            using (SolidBrush fill = new SolidBrush(Color.White))
            {
                Theme.FillRound(g, fill, address, 9f * s);
            }
            Color borderColor = editing ? Theme.Accent : addressHot
                ? Color.FromArgb(198, 198, 204) : Color.FromArgb(222, 222, 227);
            using (Pen border = new Pen(borderColor, editing ? 1.6f : 1f))
            {
                Theme.DrawRound(g, border, new RectangleF(address.X + 0.5f, address.Y + 0.5f,
                    address.Width - 1f, address.Height - 1f), 9f * s);
            }

            if (_hot == "addrIcon")
            {
                using (SolidBrush hover = new SolidBrush(Color.FromArgb(13, 0, 0, 0)))
                {
                    Theme.FillRound(g, hover, new RectangleF(address.X + 6f * s, address.Y + 4f * s,
                        24f * s, 24f * s), 6f * s);
                }
            }
            Theme.DrawFolder(g, _addressIconRect, false);

            float textLeft = address.X + 34f * s;
            float textRight = _copyRect.X - 10f * s;
            if (!string.IsNullOrEmpty(_currentPath))
            {
                string fit = Theme.FitPath(g, _currentPath, Theme.Body, textRight - textLeft);
                Theme.Text(g, fit, Theme.Body, editing ? Color.Transparent : Color.FromArgb(58, 58, 60),
                    new RectangleF(textLeft, address.Y, Math.Max(0, textRight - textLeft), address.Height),
                    StringAlignment.Near, StringAlignment.Center, true);
            }
            else
            {
                Theme.Text(g, L.T("No workspace selected", "未选择工作区"), Theme.Body, Theme.TextTertiary,
                    new RectangleF(textLeft, address.Y, Math.Max(0, textRight - textLeft), address.Height),
                    StringAlignment.Near, StringAlignment.Center, true);
            }

            using (Pen separator = new Pen(Color.FromArgb(233, 233, 238), 1f))
            {
                float sx = _copyRect.X - 5f * s;
                g.DrawLine(separator, sx, address.Y + 9f * s, sx, address.Bottom - 9f * s);
            }

            bool copyEnabled = !string.IsNullOrEmpty(_currentPath);
            if (_hot == "copy" && copyEnabled)
            {
                using (SolidBrush hover = new SolidBrush(Color.FromArgb(13, 0, 0, 0)))
                {
                    g.FillEllipse(hover, new RectangleF(_copyRect.X + 1f * s, _copyRect.Y + 1f * s,
                        _copyRect.Width - 2f * s, _copyRect.Height - 2f * s));
                }
            }
            Theme.DrawCopyGlyph(g, new RectangleF(_copyRect.X + 5f * s, _copyRect.Y + 6f * s,
                18f * s, 16f * s), copyEnabled ? Color.FromArgb(96, 96, 102) : Color.FromArgb(196, 196, 201));

            bool langHot = _hot == "lang";
            using (SolidBrush langFill = new SolidBrush(Color.FromArgb(langHot ? 16 : 8, 0, 0, 0)))
            {
                Theme.FillRound(g, langFill, _languageRect, 8f * s);
            }
            float half = _languageRect.Width / 2f;
            RectangleF activeHalf = new RectangleF(L.Chinese ? _languageRect.X : _languageRect.X + half,
                _languageRect.Y, half, _languageRect.Height);
            using (SolidBrush activeFill = new SolidBrush(Color.FromArgb(24, Theme.Accent)))
            {
                Theme.FillRound(g, activeFill, activeHalf, 7f * s);
            }
            Theme.Text(g, "中", Theme.SmallBold,
                L.Chinese ? Theme.Accent : Color.FromArgb(120, 120, 126),
                new RectangleF(_languageRect.X, _languageRect.Y, half, _languageRect.Height),
                StringAlignment.Center, StringAlignment.Center, true);
            Theme.Text(g, "EN", Theme.SmallBold,
                L.Chinese ? Color.FromArgb(120, 120, 126) : Theme.Accent,
                new RectangleF(_languageRect.X + half, _languageRect.Y, half, _languageRect.Height),
                StringAlignment.Center, StringAlignment.Center, true);

            bool shortcutHot = _hot == "shortcuts";
            using (SolidBrush shortcutFill = new SolidBrush(shortcutHot
                ? Color.FromArgb(20, Theme.Accent)
                : Color.FromArgb(8, 0, 0, 0)))
            {
                Theme.FillRound(g, shortcutFill, _shortcutRect, 8f * s);
            }
            Theme.Text(g, "?", Theme.BodyBold,
                shortcutHot ? Theme.Accent : Color.FromArgb(118, 118, 124),
                _shortcutRect, StringAlignment.Center, StringAlignment.Center, true);

            for (int i = 0; i < _traffic.Length; i++)
            {
                Theme.DrawTrafficLight(g, _traffic[i], TrafficKinds[i], true, _trafficHover == i);
            }
        }

        private void PaintNavButton(Graphics g, RectangleF rect, bool left, bool enabled, bool hot, bool pressed)
        {
            float s = S;
            if (enabled && (hot || pressed))
            {
                using (SolidBrush hover = new SolidBrush(Color.FromArgb(pressed ? 24 : 13, 0, 0, 0)))
                {
                    g.FillEllipse(hover, new RectangleF(rect.X + 1f * s, rect.Y + 1f * s,
                        rect.Width - 2f * s, rect.Height - 2f * s));
                }
            }
            Color color = enabled ? Color.FromArgb(88, 88, 94) : Color.FromArgb(198, 198, 203);
            Theme.DrawChevron(g, rect, left, color, 1.7f * s);
        }

        private void PaintHeader(Graphics g)
        {
            float s = S;
            float centerY = _headerRect.Y + _headerRect.Height / 2f;
            Color color = Color.FromArgb(134, 134, 139);

            PaintHeaderLabel(g, L.T("Name", "名称"), _nameX, _dateX - 12f * s, StringAlignment.Near, _sortColumn == "name", color);
            PaintHeaderLabel(g, L.T("Date Modified", "修改日期"), _dateX, _typeX - 8f * s, StringAlignment.Near, _sortColumn == "date", color);
            PaintHeaderLabel(g, L.T("Type", "类型"), _typeX, _sizeX - 8f * s, StringAlignment.Near, _sortColumn == "type", color);
            PaintHeaderLabel(g, L.T("Size", "大小"), _sizeX, _sizeRight, StringAlignment.Far, _sortColumn == "size", color);

            using (Pen pen = new Pen(Color.FromArgb(236, 236, 240), 1f))
            {
                float y = _headerRect.Bottom - 0.5f;
                g.DrawLine(pen, _headerRect.X, y, _headerRect.Right, y);
            }

            if (_hoverHeader >= 0)
            {
                float x0 = _hoverHeader == 0 ? _nameX : _hoverHeader == 1 ? _dateX :
                           _hoverHeader == 2 ? _typeX : _sizeX;
                float x1 = _hoverHeader == 0 ? _dateX : _hoverHeader == 1 ? _typeX :
                           _hoverHeader == 2 ? _sizeX : _sizeRight;
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(6, 0, 0, 0)))
                {
                    g.FillRectangle(brush, new RectangleF(x0, _headerRect.Y, x1 - x0, _headerRect.Height - 1f));
                }
            }
        }

        private void PaintHeaderLabel(Graphics g, string text, float left, float right,
            StringAlignment align, bool active, Color color)
        {
            float s = S;
            float centerY = _headerRect.Y + _headerRect.Height / 2f;
            float width = Theme.Measure(g, text, Theme.Small);
            RectangleF labelRect = new RectangleF(left, _headerRect.Y,
                Math.Max(0, right - left), _headerRect.Height);
            Theme.Text(g, text, Theme.Small, active ? Color.FromArgb(96, 96, 102) : color,
                labelRect, align, StringAlignment.Center, true);
            if (!active) return;

            float arrowX;
            if (align == StringAlignment.Far)
            {
                arrowX = right - width - 10f * s;
            }
            else
            {
                arrowX = left + width + 3f * s;
            }
            Theme.DrawSortArrow(g, arrowX, centerY, _sortAscending, Theme.Accent);
        }

        private void PaintFileList(Graphics g)
        {
            float s = S;
            if (_loading)
            {
                PaintLoading(g);
                return;
            }
            if (_loadError != null)
            {
                PaintLoadError(g);
                return;
            }
            if (_items.Count == 0)
            {
                PaintEmptyFolder(g);
                return;
            }

            Region oldClip = g.Clip.Clone();
            g.SetClip(_listRect);
            try
            {
                int first = Math.Max(0, _scroll / _rowHeight);
                int last = Math.Min(_items.Count - 1, (_scroll + (int)_listRect.Height) / _rowHeight + 1);
                for (int i = first; i <= last; i++)
                {
                    FileItem item = _items[i];
                    float top = _listRect.Y + i * _rowHeight - _scroll;
                    RectangleF row = new RectangleF(_listRect.X, top, _listRect.Width, _rowHeight);
                    bool selected = _selected.Contains(i);
                    bool hover = _hoverRow == i && !selected;

                    if (selected || hover)
                    {
                        RectangleF highlight = new RectangleF(row.X + 8f * s, row.Y + 1f * s,
                            row.Width - 16f * s, row.Height - 2f * s);
                        using (SolidBrush brush = new SolidBrush(selected ? Theme.Accent : Color.FromArgb(9, 0, 0, 0)))
                        {
                            Theme.FillRound(g, brush, highlight, 6f * s);
                        }
                    }

                    float iconX = row.X + 16f * s;
                    float iconY = row.Y + (row.Height - 20f * s) / 2f;
                    RectangleF iconRect = new RectangleF(iconX, iconY, 20f * s, 20f * s);
                    if (item.IsFolder)
                    {
                        Theme.DrawFolder(g, iconRect, selected);
                    }
                    else if (item.Icon != null)
                    {
                        g.DrawImage(item.Icon, iconRect);
                    }
                    else
                    {
                        PaintDocumentIcon(g, iconRect, selected);
                    }

                    Color primary = selected ? Color.White : Theme.TextPrimary;
                    Color secondary = selected ? Color.FromArgb(225, 235, 255) : Color.FromArgb(110, 110, 116);

                    float nameX = row.X + 44f * s;
                    Theme.Text(g, item.Name, Theme.Body, primary,
                        new RectangleF(nameX, row.Y, Math.Max(0, _nameRight - nameX), row.Height),
                        StringAlignment.Near, StringAlignment.Center, true);

                    Theme.Text(g, Format.Date(item.Modified), Theme.Body, secondary,
                        new RectangleF(_dateX, row.Y, _typeX - 8f * s - _dateX, row.Height),
                        StringAlignment.Near, StringAlignment.Center, true);

                    Theme.Text(g, item.TypeName, Theme.Body, secondary,
                        new RectangleF(_typeX, row.Y, _sizeX - 8f * s - _typeX, row.Height),
                        StringAlignment.Near, StringAlignment.Center, true);

                    string size = item.IsFolder ? string.Empty : Format.Size(item.Size);
                    Theme.Text(g, size, Theme.Body, secondary,
                        new RectangleF(_sizeX, row.Y, _sizeRight - _sizeX, row.Height),
                        StringAlignment.Far, StringAlignment.Center, true);
                }
            }
            finally
            {
                g.Clip = oldClip;
                oldClip.Dispose();
            }

            if (_hasScrollbar && _scrollThumbRect.Height > 0)
            {
                bool hoverScroll = _hot == "scroll" || _scrollbarDragging;
                Color thumbColor = hoverScroll
                    ? Color.FromArgb(120, 0, 0, 0)
                    : Color.FromArgb(76, 0, 0, 0);
                using (SolidBrush brush = new SolidBrush(thumbColor))
                {
                    Theme.FillRound(g, brush, _scrollThumbRect, _scrollThumbRect.Width / 2f);
                }
            }
        }

        private void PaintDocumentIcon(Graphics g, RectangleF rect, bool selected)
        {
            float s = S;
            Color page = selected ? Color.FromArgb(225, 235, 255) : Color.White;
            Color edge = selected ? Color.FromArgb(180, 205, 255) : Color.FromArgb(196, 196, 202);
            RectangleF body = new RectangleF(rect.X + rect.Width * 0.16f, rect.Y + rect.Height * 0.08f,
                rect.Width * 0.68f, rect.Height * 0.84f);
            using (GraphicsPath path = new GraphicsPath())
            {
                float fold = rect.Width * 0.26f;
                path.AddLine(body.X, body.Y, body.Right - fold, body.Y);
                path.AddLine(body.Right - fold, body.Y, body.Right, body.Y + fold);
                path.AddLine(body.Right, body.Y + fold, body.Right, body.Bottom);
                path.AddLine(body.Right, body.Bottom, body.X, body.Bottom);
                path.CloseFigure();
                using (SolidBrush fill = new SolidBrush(page)) g.FillPath(fill, path);
                using (Pen pen = new Pen(edge, 1f)) g.DrawPath(pen, path);
                using (Pen line = new Pen(Color.FromArgb(selected ? 190 : 220, 90, 90, 96), 1f))
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        float y = body.Y + body.Height * (0.30f + i * 0.16f);
                        g.DrawLine(line, body.X + body.Width * 0.16f, y,
                            body.Right - body.Width * 0.16f, y);
                    }
                }
            }
        }

        private void PaintWelcome(Graphics g)
        {
            float s = S;
            float centerX = _listRect.Right - _listRect.Width / 2f;
            float centerY = _toolbarRect.Bottom + (ClientSize.Height - _toolbarRect.Bottom) / 2f;

            float iconSize = 84f * s;
            RectangleF iconRect = new RectangleF(centerX - iconSize / 2f, centerY - 166f * s, iconSize, iconSize);
            if (_appIconLarge != null)
            {
                g.DrawImage(_appIconLarge, iconRect);
            }
            else
            {
                Theme.DrawFolder(g, new RectangleF(centerX - 36f * s, centerY - 150f * s, 72f * s, 64f * s), false);
            }

            bool missingWorkspace = _workspaces.Count > 0;
            Theme.Text(g, missingWorkspace ? L.T("Workspace unavailable", "工作区暂不可用") : L.T("LiteFinder", "轻寻"), Theme.Title, Theme.TextPrimary,
                new RectangleF(_listRect.X, centerY - 64f * s, _listRect.Width, 36f * s),
                StringAlignment.Center, StringAlignment.Center, false);

            Theme.Text(g, missingWorkspace ? L.T("The folder on the left is missing or inaccessible", "左侧的工作区文件夹不存在或无法访问") : L.T("macOS-style file workspaces", "macOS 风格的文件工作区"),
                Theme.Body, Theme.TextSecondary,
                new RectangleF(_listRect.X, centerY - 24f * s, _listRect.Width, 22f * s),
                StringAlignment.Center, StringAlignment.Center, false);
            Theme.Text(g, missingWorkspace ? L.T("Add or select an available folder to start", "添加或选择一个可用的文件夹即可开始") : L.T("Add your favorite folders on the left and open them anytime.", "把常用文件夹添加到左侧，随时打开。"),
                Theme.Body, Theme.TextSecondary,
                new RectangleF(_listRect.X, centerY - 2f * s, _listRect.Width, 22f * s),
                StringAlignment.Center, StringAlignment.Center, false);

            bool hot = _hot == "welcome";
            bool pressed = _pressed == "welcome";
            Color fill = pressed ? Theme.AccentDeep : hot ? Color.FromArgb(0, 116, 240) : Theme.Accent;
            using (SolidBrush brush = new SolidBrush(fill))
            {
                Theme.FillRound(g, brush, _welcomeButtonRect, 8f * s);
            }
            Theme.Text(g, L.T("Open Workspace", "打开工作区"), Theme.Body, Color.White, _welcomeButtonRect,
                StringAlignment.Center, StringAlignment.Center, false);

            Theme.Text(g, "Ctrl + O", Theme.Small, Theme.TextTertiary,
                new RectangleF(_listRect.X, _welcomeButtonRect.Bottom + 8f * s, _listRect.Width, 18f * s),
                StringAlignment.Center, StringAlignment.Center, false);
        }

        private void PaintLoading(Graphics g)
        {
            float s = S;
            float centerX = _listRect.Right - _listRect.Width / 2f;
            float centerY = _listRect.Y + _listRect.Height / 2f;
            RectangleF spinner = new RectangleF(centerX - 12f * s, centerY - 44f * s, 24f * s, 24f * s);
            using (Pen pen = new Pen(Theme.Accent, 2.4f * s))
            {
                pen.StartCap = LineCap.Round;
                g.DrawArc(pen, spinner, _spinnerAngle, 280f);
            }
            Theme.Text(g, L.T("Reading folder…", "正在读取文件夹…"), Theme.Body, Theme.TextSecondary,
                new RectangleF(_listRect.X, centerY - 6f * s, _listRect.Width, 24f * s),
                StringAlignment.Center, StringAlignment.Center, false);
        }

        private void PaintEmptyFolder(Graphics g)
        {
            float s = S;
            float centerX = _listRect.Right - _listRect.Width / 2f;
            float centerY = _listRect.Y + _listRect.Height / 2f;
            Theme.DrawEmptyFolder(g, new RectangleF(centerX - 32f * s, centerY - 104f * s, 64f * s, 56f * s));
            Theme.Text(g, L.T("This folder is empty", "文件夹为空"), Theme.Heading, Theme.TextPrimary,
                new RectangleF(_listRect.X, centerY - 30f * s, _listRect.Width, 26f * s),
                StringAlignment.Center, StringAlignment.Center, false);
            Theme.Text(g, L.T("Copy files here, or open another workspace from the left.", "把文件复制到这里，或者从左侧打开其他工作区。"), Theme.Body, Theme.TextSecondary,
                new RectangleF(_listRect.X, centerY, _listRect.Width, 22f * s),
                StringAlignment.Center, StringAlignment.Center, false);
        }

        private void PaintLoadError(Graphics g)
        {
            float s = S;
            float centerX = _listRect.Right - _listRect.Width / 2f;
            float centerY = _listRect.Y + _listRect.Height / 2f;
            RectangleF warning = new RectangleF(centerX - 22f * s, centerY - 102f * s, 44f * s, 44f * s);
            using (Pen pen = new Pen(Color.FromArgb(255, 159, 10), 2.2f * s))
            {
                pen.StartCap = LineCap.Round;
                g.DrawEllipse(pen, warning);
                g.DrawLine(pen, centerX, warning.Y + 11f * s, centerX, warning.Y + 25f * s);
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(255, 159, 10)))
                {
                    g.FillEllipse(brush, new RectangleF(centerX - 1.6f * s, warning.Y + 30f * s, 3.2f * s, 3.2f * s));
                }
            }
            Theme.Text(g, L.T("Could not open this folder", "无法打开这个文件夹"), Theme.Heading, Theme.TextPrimary,
                new RectangleF(_listRect.X, centerY - 30f * s, _listRect.Width, 26f * s),
                StringAlignment.Center, StringAlignment.Center, false);
            Theme.Text(g, _loadError, Theme.Body, Theme.TextSecondary,
                new RectangleF(_listRect.X, centerY, _listRect.Width, 22f * s),
                StringAlignment.Center, StringAlignment.Center, false);

            bool hot = _hot == "retry";
            using (SolidBrush brush = new SolidBrush(hot ? Color.FromArgb(38, 0, 0, 0) : Color.FromArgb(18, 0, 0, 0)))
            {
                Theme.FillRound(g, brush, _emptyButtonRect, 8f * s);
            }
            Theme.Text(g, L.T("Retry", "重试"), Theme.Body, Theme.TextPrimary, _emptyButtonRect,
                StringAlignment.Center, StringAlignment.Center, false);
        }

        private void PaintStatusBar(Graphics g)
        {
            float s = S;
            using (Pen pen = new Pen(Color.FromArgb(236, 236, 240), 1f))
            {
                float y = _statusRect.Y + 0.5f;
                g.DrawLine(pen, _statusRect.X, y, _statusRect.Right, y);
            }
            int folders = 0;
            int files = 0;
            foreach (FileItem item in _items)
            {
                if (item.IsFolder) folders++;
                else files++;
            }
            string leftText;
            if (_loading) leftText = L.T("Loading…", "正在载入…");
            else if (_loadError != null) leftText = L.T("Unreadable", "无法读取");
            else if (L.Chinese) leftText = folders + " 个文件夹  ·  " + files + " 个文件";
            else leftText = folders + (folders == 1 ? " folder  ·  " : " folders  ·  ") +
                files + (files == 1 ? " file" : " files");
            Theme.Text(g, leftText, Theme.Small, Theme.TextTertiary,
                new RectangleF(_statusRect.X + 18f * s, _statusRect.Y, _statusRect.Width * 0.5f, _statusRect.Height),
                StringAlignment.Near, StringAlignment.Center, true);

            if (_selected.Count > 0)
            {
                long size = 0;
                foreach (int index in _selected)
                {
                    if (index >= 0 && index < _items.Count && !_items[index].IsFolder)
                    {
                        size += _items[index].Size;
                    }
                }
                string right = L.F("{0} selected", "已选择 {0} 项", _selected.Count);
                if (size > 0) right += "  ·  " + Format.Size(size);
                Theme.Text(g, right, Theme.Small, Theme.TextTertiary,
                    new RectangleF(_statusRect.X, _statusRect.Y, _statusRect.Width - 18f * s, _statusRect.Height),
                    StringAlignment.Far, StringAlignment.Center, true);
            }
        }

        private void PaintSidebar(Graphics g)
        {
            float s = S;
            bool logoHot = _hot == "logo";
            if (logoHot)
            {
                using (SolidBrush hover = new SolidBrush(Color.FromArgb(18, Theme.Accent)))
                {
                    Theme.FillRound(g, hover, new RectangleF(_logoRect.X - 3f * s, _logoRect.Y - 3f * s,
                        _logoRect.Width + 6f * s, _logoRect.Height + 6f * s), 9f * s);
                }
            }
            if (_appIconLarge != null)
            {
                InterpolationMode previous = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(_appIconLarge, _logoRect);
                g.InterpolationMode = previous;
            }
            else
            {
                Theme.DrawFolder(g, _logoRect, false);
            }

            bool openHot = _hot == "open";
            bool openPressed = _pressed == "open";
            Color openFill = openPressed
                ? Color.FromArgb(48, Theme.Accent)
                : openHot ? Color.FromArgb(32, Theme.Accent) : Color.FromArgb(20, Theme.Accent);
            using (SolidBrush brush = new SolidBrush(openFill))
            {
                Theme.FillRound(g, brush, _openRect, 8f * s);
            }
            RectangleF plusIcon = new RectangleF(_openRect.X + 10f * s, _openRect.Y + 8f * s, 14f * s, 14f * s);
            Theme.DrawPlus(g, plusIcon, Theme.Accent, 1.7f * s);
            Theme.Text(g, L.T("Open Workspace", "打开工作区"), Theme.Body, Theme.Accent,
                new RectangleF(_openRect.X + 30f * s, _openRect.Y, _openRect.Width - 34f * s, _openRect.Height),
                StringAlignment.Near, StringAlignment.Center, true);

            Region sidebarClip = g.Clip.Clone();
            g.SetClip(new RectangleF(0, _sidebarRowsTop, _sidebarRect.Width,
                Math.Max(0, _autoRowRect.Top - 6f * s - _sidebarRowsTop)));
            try
            {
                for (int i = 0; i < _sidebarRowRects.Length && i < _workspaces.Count; i++)
                {
                    WorkspaceState workspace = _workspaces[i];
                    RectangleF row = _sidebarRowRects[i];
                    bool selected = _currentPath != null && _activeWorkspace != null &&
                                    string.Equals(_activeWorkspace, workspace.Path, StringComparison.OrdinalIgnoreCase);
                    bool hover = _hoverSidebar == i && !selected;
                    if (selected || hover)
                    {
                        using (SolidBrush brush = new SolidBrush(selected ? Theme.Accent : Color.FromArgb(10, 0, 0, 0)))
                        {
                            Theme.FillRound(g, brush, row, 8f * s);
                        }
                    }

                    // Never touches the file system: a disconnected share must
                    // not stall painting. PathProbe updates off the UI thread.
                    bool exists = PathProbe.Exists(workspace.Path);
                    float iconSize = 18f * s;
                    RectangleF iconRect = new RectangleF(row.X + 10f * s, row.Y + (row.Height - iconSize) / 2f,
                        iconSize, iconSize);
                    Theme.DrawFolder(g, iconRect, selected);

                    Color textColor = selected ? Color.White :
                        (exists ? Color.FromArgb(50, 50, 54) : Color.FromArgb(156, 156, 162));
                    Theme.Text(g, Paths.DisplayName(workspace.Path), Theme.Body, textColor,
                        new RectangleF(row.X + 38f * s, row.Y, row.Width - 46f * s, row.Height),
                        StringAlignment.Near, StringAlignment.Center, true);
                }
            }
            finally
            {
                g.Clip = sidebarClip;
                sidebarClip.Dispose();
            }

            if (_hasSidebarScrollbar && _sidebarScrollThumb.Height > 0f)
            {
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                {
                    Theme.FillRound(g, brush, _sidebarScrollThumb, _sidebarScrollThumb.Width / 2f);
                }
            }

            if (_workspaces.Count == 0)
            {
                Theme.Text(g, L.T("No workspaces yet", "还没有工作区"), Theme.Body, Color.FromArgb(142, 142, 148),
                    new RectangleF(20f * s, _sidebarRowsTop, _sidebarRect.Width - 40f * s, 22f * s),
                    StringAlignment.Near, StringAlignment.Center, false);
                Theme.Text(g, L.T("Use Open Workspace above to add one", "点击上方「打开工作区」添加"), Theme.Small, Color.FromArgb(166, 166, 172),
                    new RectangleF(20f * s, _sidebarRowsTop + 22f * s, _sidebarRect.Width - 40f * s, 20f * s),
                    StringAlignment.Near, StringAlignment.Center, false);
            }

            bool autoHover = _hot == "auto";
            if (autoHover)
            {
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(10, 0, 0, 0)))
                {
                    Theme.FillRound(g, brush, _autoRowRect, 8f * s);
                }
            }
            using (Pen line = new Pen(Color.FromArgb(225, 225, 230), 1f))
            {
                float y = _autoRowRect.Top - 5f * s;
                g.DrawLine(line, 16f * s, y, _sidebarRect.Width - 16f * s, y);
            }
            Theme.Text(g, L.T("Launch at startup", "开机自动启动"), Theme.Body, Color.FromArgb(96, 96, 102),
                new RectangleF(20f * s, _autoRowRect.Y, _autoSwitchRect.X - 28f * s, _autoRowRect.Height),
                StringAlignment.Near, StringAlignment.Center, true);
            Theme.DrawSwitch(g, _autoSwitchRect, _autoStartOn);

            string versionLabel = L.T("LiteFinder", "轻寻") + " v" + AppVersion();
            Theme.Text(g, versionLabel, Theme.Small,
                _hot == "version" ? Theme.Accent : Color.FromArgb(150, 150, 156),
                _versionRect, StringAlignment.Near, StringAlignment.Center, true);
        }

        private static string AppVersion()
        {
            string version = Application.ProductVersion;
            if (string.IsNullOrEmpty(version)) version = "2.1.0";
            int metadata = version.IndexOf('+');
            if (metadata >= 0) version = version.Substring(0, metadata);
            return version;
        }

        private void OpenReleases()
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo("https://github.com/somewhater/litefinder/releases");
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch
            {
            }
        }

        private void PaintWindowBorder(Graphics g)
        {
            float s = S;
            int width = ClientSize.Width;
            int height = ClientSize.Height;
            if (WindowState == FormWindowState.Maximized)
            {
                using (Pen pen = new Pen(Theme.WindowBorder, 1f))
                {
                    g.DrawRectangle(pen, 0.5f, 0.5f, width - 1.5f, height - 1.5f);
                }
                return;
            }
            using (Pen pen = new Pen(Color.FromArgb(205, 205, 211), 1f))
            using (GraphicsPath path = Theme.Round(new RectangleF(0.5f, 0.5f, width - 1.5f, height - 1.5f), 12f * s))
            {
                g.DrawPath(pen, path);
            }
        }

        private void PaintToast(Graphics g)
        {
            if (string.IsNullOrEmpty(_toast)) return;
            if (DateTime.Now >= _toastUntil) return;
            float s = S;
            float textWidth = Theme.Measure(g, _toast, Theme.Body);
            float width = textWidth + 60f * s;
            float height = 34f * s;
            float centerX = _sidebarRect.Right + (ClientSize.Width - _sidebarRect.Right) / 2f;
            float bottom = _statusRect.Top - 18f * s;
            if (string.IsNullOrEmpty(_currentPath)) bottom = ClientSize.Height - 40f * s;
            RectangleF pill = new RectangleF(centerX - width / 2f, bottom - height, width, height);
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(28, 0, 0, 0)))
            {
                Theme.FillRound(g, shadow, new RectangleF(pill.X, pill.Y + 3f * s, pill.Width, pill.Height), 10f * s);
            }
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(240, 34, 34, 38)))
            {
                Theme.FillRound(g, fill, pill, 10f * s);
            }
            Theme.DrawCheck(g, new RectangleF(pill.X + 14f * s, pill.Y + 10f * s, 14f * s, 14f * s), Color.White);
            Theme.Text(g, _toast, Theme.Body, Color.White,
                new RectangleF(pill.X + 34f * s, pill.Y, pill.Width - 44f * s, pill.Height),
                StringAlignment.Near, StringAlignment.Center, false);
        }
    }
}