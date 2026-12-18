using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LiteFinder
{
    internal sealed class TrayBadgeForm : Form
    {
        private static readonly IntPtr HwndTopmost = new IntPtr(-1);
        private const uint SwpNoActivate = 0x0010;
        private const uint SwpShowWindow = 0x0040;

        private readonly Bitmap _bitmap;

        public event EventHandler RestoreRequested;
        public event EventHandler ContextRequested;

        public TrayBadgeForm(Icon icon)
        {
            if (icon != null)
            {
                try { _bitmap = icon.ToBitmap(); } catch { }
            }
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Text = "LiteFinderTray";
            BackColor = Color.White;
            Size = new Size(48, 48);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        // Screen-space rectangle of the badge in physical pixels.
        public Rectangle ScreenRect
        {
            get { return IsHandleCreated ? Native.GetWindowRectangle(Handle) : Rectangle.Empty; }
        }

        // Anchors the badge just above the notification area of the taskbar,
        // on whichever monitor hosts the taskbar.
        public void ShowNearTray()
        {
            Native.TrayPlacement placement = Native.GetTrayPlacement();
            float scale = placement.Scale <= 0f ? 1f : placement.Scale;
            int size = Math.Max(30, (int)Math.Round(42f * scale));
            int margin = Math.Max(6, (int)Math.Round(10f * scale));
            Rectangle work = placement.WorkArea;
            Rectangle tray = placement.TrayRect;

            int x;
            int y;
            if (placement.Horizontal)
            {
                bool dockedTop = work.Top > placement.Monitor.Top + 1;
                x = tray.Right - size - margin;
                y = dockedTop ? work.Top + margin : work.Bottom - size - margin;
            }
            else
            {
                bool dockedLeft = work.Left > placement.Monitor.Left + 1;
                x = dockedLeft ? work.Left + margin : work.Right - size - margin;
                y = tray.Bottom - size - margin;
            }
            if (x < work.Left) x = work.Left;
            if (y < work.Top) y = work.Top;
            if (x + size > work.Right) x = work.Right - size;
            if (y + size > work.Bottom) y = work.Bottom - size;

            MinimumSize = new Size(1, 1);
            Size = new Size(size, size);
            Location = new Point(x, y);
            if (!Visible) Show();
            SetWindowPos(Handle, HwndTopmost, x, y, size, size, SwpNoActivate | SwpShowWindow);
            BringToFront();
            Invalidate();
        }

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter,
            int x, int y, int width, int height, uint flags);

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath path = Theme.Round(new RectangleF(0, 0, Width, Height), Width * 0.28f))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath path = Theme.Round(rect, Width * 0.28f))
            using (SolidBrush fill = new SolidBrush(Color.White))
            using (Pen border = new Pen(Color.FromArgb(206, 208, 216), 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            float iconSize = Width * 0.68f;
            RectangleF iconRect = new RectangleF((Width - iconSize) / 2f, (Height - iconSize) / 2f,
                iconSize, iconSize);
            if (_bitmap != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(_bitmap, iconRect);
            }
            else
            {
                Theme.DrawFolder(g, iconRect, false);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Trace.Write("badge mouse down " + e.Button);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Trace.Write("badge mouse up " + e.Button);
            if (e.Button == MouseButtons.Left)
            {
                if (RestoreRequested != null) RestoreRequested(this, EventArgs.Empty);
            }
            else if (e.Button == MouseButtons.Right)
            {
                if (ContextRequested != null) ContextRequested(this, EventArgs.Empty);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _bitmap != null) _bitmap.Dispose();
            base.Dispose(disposing);
        }
    }
}