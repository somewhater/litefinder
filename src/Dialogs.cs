using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LiteFinder
{
    internal sealed class ShortcutHelpForm : Form
    {
        private static readonly string[,] Rows = new string[,]
        {
            { "Ctrl + O", "Open Workspace", "打开工作区", "Ctrl + O" },
            { "Ctrl + L", "Edit address bar", "编辑地址栏", "Ctrl + L" },
            { "Alt + \u2190", "Back", "后退", "Alt + \u2190" },
            { "Alt + \u2192", "Forward", "前进", "Alt + \u2192" },
            { "Alt + \u2191", "Go up one level", "上一级", "Alt + \u2191" },
            { "Enter / Double-click", "Open file or folder", "打开文件或文件夹", "Enter / 双击" },
            { "Ctrl + C", "Copy selection / current path", "复制选中项 / 当前路径", "Ctrl + C" },
            { "Ctrl + X", "Cut selection", "剪切选中项", "Ctrl + X" },
            { "Ctrl + V", "Paste", "粘贴", "Ctrl + V" },
            { "Delete", "Move to Recycle Bin (with confirmation)", "移到回收站（会先确认）", "Delete" },
            { "F2", "Rename", "重命名", "F2" },
            { "F5", "Refresh", "刷新", "F5" },
            { "Ctrl + A", "Select all", "全选", "Ctrl + A" },
            { "Esc", "Cancel editing / close dialog", "取消编辑 / 关闭弹窗", "Esc" }
        };

        private readonly float _scale;
        private RectangleF _closeRect;
        private bool _closeHot;

        public ShortcutHelpForm(float scale)
        {
            _scale = scale <= 0f ? 1f : scale;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            KeyPreview = true;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            Text = L.T("Keyboard Shortcuts", "快捷键");
            Size = new Size(Px(460), Px(480));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        private int Px(float value)
        {
            return (int)Math.Round(value * _scale);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath path = Theme.Round(new RectangleF(0, 0, Width, Height), Px(14)))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
            _closeRect = new RectangleF(Width - Px(42), Px(12), Px(26), Px(26));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            using (Pen border = new Pen(Color.FromArgb(214, 216, 222), 1f))
            {
                g.DrawPath(border, Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Px(14)));
            }

            Theme.Text(g, L.T("Keyboard Shortcuts", "快捷键"), Theme.Heading, Theme.TextPrimary,
                new RectangleF(Px(24), Px(18), Width - Px(90), Px(28)),
                StringAlignment.Near, StringAlignment.Center, false);

            using (SolidBrush closeFill = new SolidBrush(_closeHot
                ? Color.FromArgb(235, 235, 238)
                : Color.FromArgb(247, 247, 249)))
            {
                Theme.FillRound(g, closeFill, _closeRect, Px(8));
            }
            float cx = _closeRect.X + _closeRect.Width / 2f;
            float cy = _closeRect.Y + _closeRect.Height / 2f;
            float arm = Px(5);
            using (Pen closePen = new Pen(Color.FromArgb(110, 110, 116), 1.6f * _scale))
            {
                g.DrawLine(closePen, cx - arm, cy - arm, cx + arm, cy + arm);
                g.DrawLine(closePen, cx + arm, cy - arm, cx - arm, cy + arm);
            }

            using (Pen line = new Pen(Color.FromArgb(233, 233, 238), 1f))
            {
                g.DrawLine(line, Px(24), Px(58), Width - Px(24), Px(58));
            }

            float rowTop = Px(74);
            float rowHeight = Px(27);
            float keyWidth = Px(150);
            for (int i = 0; i < Rows.GetLength(0); i++)
            {
                float y = rowTop + i * rowHeight;
                RectangleF keyRect = new RectangleF(Px(24), y + Px(2), keyWidth, Px(22));
                using (SolidBrush keyFill = new SolidBrush(Color.FromArgb(246, 246, 248)))
                {
                    Theme.FillRound(g, keyFill, keyRect, Px(6));
                }
                Theme.Text(g, L.Chinese ? Rows[i, 3] : Rows[i, 0], Theme.SmallBold, Color.FromArgb(92, 92, 99),
                    new RectangleF(keyRect.X + Px(9), keyRect.Y, keyRect.Width - Px(18), keyRect.Height),
                    StringAlignment.Near, StringAlignment.Center, true);
                Theme.Text(g, L.Chinese ? Rows[i, 2] : Rows[i, 1], Theme.Body, Theme.TextPrimary,
                    new RectangleF(Px(190), y, Width - Px(214), rowHeight),
                    StringAlignment.Near, StringAlignment.Center, true);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hot = _closeRect.Contains(e.Location);
            if (hot != _closeHot)
            {
                _closeHot = hot;
                Cursor = hot ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && _closeRect.Contains(e.Location)) Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                Close();
            }
        }
    }

    internal sealed class ConfirmDialog : Form
    {
        private readonly string _title;
        private readonly string _message;
        private readonly string _confirmText;
        private readonly float _scale;
        private RectangleF _cancelRect;
        private RectangleF _confirmRect;
        private string _hotButton;

        private ConfirmDialog(string title, string message, string confirmText, float scale)
        {
            _title = title;
            _message = message;
            _confirmText = confirmText;
            _scale = scale <= 0f ? 1f : scale;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;
            KeyPreview = true;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            Text = title;
            // A safety prompt must never open behind another window, where it
            // would leave the main window looking frozen.
            TopMost = true;
            Size = new Size(Px(430), Px(210));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        private int Px(float value)
        {
            return (int)Math.Round(value * _scale);
        }

        public static bool Ask(IWin32Window owner, string title, string message, string confirmText, float scale)
        {
            using (ConfirmDialog dialog = new ConfirmDialog(title, message, confirmText, scale))
            {
                return dialog.ShowDialog(owner) == DialogResult.OK;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath path = Theme.Round(new RectangleF(0, 0, Width, Height), Px(14)))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
            float confirmWidth = Px(124);
            float cancelWidth = Px(78);
            float gap = Px(10);
            float bottom = Height - Px(52);
            _confirmRect = new RectangleF(Width - Px(24) - confirmWidth, bottom, confirmWidth, Px(34));
            _cancelRect = new RectangleF(_confirmRect.X - gap - cancelWidth, bottom, cancelWidth, Px(34));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);

            using (Pen border = new Pen(Color.FromArgb(214, 216, 222), 1f))
            {
                g.DrawPath(border, Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Px(14)));
            }

            Theme.Text(g, _title, Theme.Heading, Theme.TextPrimary,
                new RectangleF(Px(24), Px(18), Width - Px(48), Px(28)),
                StringAlignment.Near, StringAlignment.Center, false);

            Rectangle messageRect = new Rectangle(Px(24), Px(54), Width - Px(48), Px(78));
            TextRenderer.DrawText(g, _message, Theme.Body, messageRect,
                Color.FromArgb(70, 70, 76), TextFormatFlags.Left | TextFormatFlags.Top |
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

            DrawButton(g, _cancelRect, L.T("Cancel", "取消"), false, _hotButton == "cancel");
            DrawButton(g, _confirmRect, _confirmText, true, _hotButton == "confirm");
        }

        private void DrawButton(Graphics g, RectangleF rect, string text, bool danger, bool hot)
        {
            Color fill;
            Color fore;
            if (danger)
            {
                fill = hot ? Color.FromArgb(220, 40, 34) : Color.FromArgb(255, 59, 48);
                fore = Color.White;
            }
            else
            {
                fill = hot ? Color.FromArgb(232, 232, 236) : Color.FromArgb(243, 243, 246);
                fore = Color.FromArgb(80, 80, 86);
            }
            using (SolidBrush brush = new SolidBrush(fill))
            {
                Theme.FillRound(g, brush, rect, Px(8));
            }
            Theme.Text(g, text, Theme.BodyBold, fore, rect,
                StringAlignment.Center, StringAlignment.Center, true);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string hot = _confirmRect.Contains(e.Location) ? "confirm" :
                _cancelRect.Contains(e.Location) ? "cancel" : null;
            if (hot != _hotButton)
            {
                _hotButton = hot;
                Cursor = hot == null ? Cursors.Default : Cursors.Hand;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (_confirmRect.Contains(e.Location))
            {
                DialogResult = DialogResult.OK;
                Close();
            }
            else if (_cancelRect.Contains(e.Location))
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }
    }
}