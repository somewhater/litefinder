using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace LiteFinder
{
    internal static class Theme
    {
        public static readonly Color Accent = Color.FromArgb(10, 132, 255);
        public static readonly Color AccentDeep = Color.FromArgb(0, 110, 235);
        public static readonly Color TextPrimary = Color.FromArgb(29, 29, 31);
        public static readonly Color TextSecondary = Color.FromArgb(106, 106, 112);
        public static readonly Color TextTertiary = Color.FromArgb(150, 150, 156);
        public static readonly Color Separator = Color.FromArgb(229, 229, 234);
        public static readonly Color WindowBorder = Color.FromArgb(210, 210, 216);
        public static readonly Color SidebarTop = Color.FromArgb(247, 247, 249);
        public static readonly Color SidebarBottom = Color.FromArgb(238, 238, 242);
        public static readonly Color ToolbarTop = Color.FromArgb(252, 252, 253);
        public static readonly Color ToolbarBottom = Color.FromArgb(248, 248, 250);
        public static readonly Color Content = Color.White;

        public static readonly Font Body;
        public static readonly Font BodyBold;
        public static readonly Font Small;
        public static readonly Font SmallBold;
        public static readonly Font Heading;
        public static readonly Font Title;
        public static readonly Font MenuFont;

        private static readonly string Family;
        private static readonly object ControlFontGate = new object();
        private static readonly Dictionary<int, Font> ControlFonts = new Dictionary<int, Font>();

        static Theme()
        {
            Family = PickFamily();
            Body = new Font(Family, 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            BodyBold = new Font(Family, 9.5f, FontStyle.Bold, GraphicsUnit.Point);
            Small = new Font(Family, 8.25f, FontStyle.Regular, GraphicsUnit.Point);
            SmallBold = new Font(Family, 8.25f, FontStyle.Bold, GraphicsUnit.Point);
            Heading = new Font(Family, 11f, FontStyle.Bold, GraphicsUnit.Point);
            Title = new Font(Family, 19f, FontStyle.Bold, GraphicsUnit.Point);
            MenuFont = new Font(Family, 9.25f, FontStyle.Regular, GraphicsUnit.Point);
        }

        // Native edit controls render text through GDI, which does not scale
        // with the monitor's DPI the way GDI+ text does. Give them a font
        // whose pixel size matches the monitor the window is currently on.
        public static Font ControlFont(float scale)
        {
            if (scale <= 0.1f) scale = 1f;
            int key = (int)Math.Round(scale * 100f);
            lock (ControlFontGate)
            {
                Font cached;
                if (ControlFonts.TryGetValue(key, out cached)) return cached;
            }
            Font font = new Font(Family, 12.667f * scale, FontStyle.Regular, GraphicsUnit.Pixel);
            lock (ControlFontGate)
            {
                Font existing;
                if (ControlFonts.TryGetValue(key, out existing))
                {
                    font.Dispose();
                    return existing;
                }
                ControlFonts[key] = font;
            }
            return font;
        }

        private static string PickFamily()
        {
            string[] families = { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI" };
            foreach (string name in families)
            {
                try
                {
                    using (Font test = new Font(name, 9f))
                    {
                        if (string.Equals(test.Name, name, StringComparison.OrdinalIgnoreCase)) return name;
                    }
                }
                catch
                {
                }
            }
            return SystemFonts.MessageBoxFont.Name;
        }

        public static GraphicsPath Round(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float max = Math.Min(rect.Width, rect.Height) / 2f;
            float d = Math.Min(radius * 2f, max * 2f);
            if (d <= 0.5f)
            {
                path.AddRectangle(rect);
                return path;
            }
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, Brush brush, RectangleF rect, float radius)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            using (GraphicsPath path = Round(rect, radius))
            {
                g.FillPath(brush, path);
            }
        }

        public static void DrawRound(Graphics g, Pen pen, RectangleF rect, float radius)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            using (GraphicsPath path = Round(rect, radius))
            {
                g.DrawPath(pen, path);
            }
        }

        public static void Text(Graphics g, string text, Font font, Color color, RectangleF rect,
            StringAlignment align, StringAlignment lineAlign, bool ellipsis)
        {
            if (string.IsNullOrEmpty(text) || rect.Width <= 0 || rect.Height <= 0) return;
            using (SolidBrush brush = new SolidBrush(color))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = align;
                format.LineAlignment = lineAlign;
                format.FormatFlags = StringFormatFlags.NoWrap;
                format.Trimming = ellipsis ? StringTrimming.EllipsisCharacter : StringTrimming.None;
                format.HotkeyPrefix = HotkeyPrefix.None;
                g.DrawString(text, font, brush, rect, format);
            }
        }

        public static void Text(Graphics g, string text, Font font, Color color, PointF point)
        {
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.DrawString(text, font, brush, point);
            }
        }

        public static float Measure(Graphics g, string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            using (StringFormat format = StringFormat.GenericTypographic)
            {
                return g.MeasureString(text, font, 1000000, format).Width;
            }
        }

        public static string FitPath(Graphics g, string path, Font font, float maxWidth)
        {
            if (string.IsNullOrEmpty(path)) return path;
            if (Measure(g, path, font) <= maxWidth) return path;
            string root = Path.GetPathRoot(path);
            if (string.IsNullOrEmpty(root)) root = string.Empty;
            string rest = path.Substring(root.Length);
            string[] parts = rest.Split(new char[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            for (int keep = parts.Length - 1; keep >= 1; keep--)
            {
                string tail = string.Join("\\", parts, keep, parts.Length - keep);
                string candidate = root + "\u2026\\" + tail;
                if (Measure(g, candidate, font) <= maxWidth) return candidate;
            }
            return root + "\u2026";
        }

        private static readonly object GlyphFontGate = new object();
        private static readonly Dictionary<int, Font> GlyphFonts = new Dictionary<int, Font>();
        private static string _glyphFamily;

        // The Windows symbol font that carries the interface icons.
        private static string GlyphFamily()
        {
            if (_glyphFamily != null) return _glyphFamily;
            string[] names = new string[] { "Segoe Fluent Icons", "Segoe MDL2 Assets", "Segoe UI Symbol" };
            foreach (string name in names)
            {
                try
                {
                    using (Font test = new Font(name, 12f, FontStyle.Regular, GraphicsUnit.Pixel))
                    {
                        if (string.Equals(test.Name, name, StringComparison.OrdinalIgnoreCase))
                        {
                            _glyphFamily = name;
                            return name;
                        }
                    }
                }
                catch
                {
                }
            }
            _glyphFamily = SystemFonts.MessageBoxFont.Name;
            return _glyphFamily;
        }

        internal static Font GlyphFont(float size)
        {
            int key = (int)Math.Round(size * 10f);
            lock (GlyphFontGate)
            {
                Font cached;
                if (GlyphFonts.TryGetValue(key, out cached)) return cached;
                Font font = new Font(GlyphFamily(), size, FontStyle.Regular, GraphicsUnit.Pixel);
                GlyphFonts[key] = font;
                return font;
            }
        }

        // Draws one symbol of the icon font, optically centered in rect.
        public static void DrawGlyph(Graphics g, RectangleF rect, string glyph, Color color, float size)
        {
            if (string.IsNullOrEmpty(glyph) || rect.Width <= 0f || rect.Height <= 0f) return;
            using (SolidBrush brush = new SolidBrush(color))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.FormatFlags = StringFormatFlags.NoWrap;
                format.Trimming = StringTrimming.None;
                // Symbol glyphs sit above the line box; nudge them down.
                float nudge = size * 0.17f;
                g.DrawString(glyph, GlyphFont(size), brush,
                    new RectangleF(rect.X, rect.Y + nudge, rect.Width, rect.Height), format);
            }
        }

        public static void DrawFolder(Graphics g, RectangleF rect, bool selected)
        {
            Color top = selected ? Color.FromArgb(250, 250, 252) : Color.FromArgb(104, 184, 255);
            Color bottom = selected ? Color.FromArgb(226, 236, 255) : Color.FromArgb(14, 122, 248);
            float radius = Math.Max(1.2f, rect.Height * 0.11f);
            float tabW = rect.Width * 0.46f;
            float tabH = rect.Height * 0.36f;
            float bodyTop = rect.Top + rect.Height * 0.17f;

            using (LinearGradientBrush brush = new LinearGradientBrush(
                new RectangleF(rect.Left, rect.Top, rect.Width, rect.Height + 1),
                top, bottom, LinearGradientMode.Vertical))
            {
                FillRound(g, brush, new RectangleF(rect.Left, rect.Top, tabW, tabH + rect.Height * 0.18f), radius);
                FillRound(g, brush, new RectangleF(rect.Left, bodyTop, rect.Width, rect.Bottom - bodyTop), radius);
            }

            if (!selected)
            {
                using (SolidBrush highlight = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
                {
                    FillRound(g, highlight,
                        new RectangleF(rect.Left + rect.Width * 0.08f, bodyTop + rect.Height * 0.05f,
                            rect.Width * 0.84f, rect.Height * 0.10f), radius * 0.6f);
                }
            }
        }

        public static void DrawEmptyFolder(Graphics g, RectangleF rect)
        {
            Color top = Color.FromArgb(238, 239, 243);
            Color bottom = Color.FromArgb(218, 220, 226);
            float radius = Math.Max(2f, rect.Height * 0.10f);
            float tabW = rect.Width * 0.46f;
            float tabH = rect.Height * 0.36f;
            float bodyTop = rect.Top + rect.Height * 0.17f;
            using (LinearGradientBrush brush = new LinearGradientBrush(
                new RectangleF(rect.Left, rect.Top, rect.Width, rect.Height + 1),
                top, bottom, LinearGradientMode.Vertical))
            {
                FillRound(g, brush, new RectangleF(rect.Left, rect.Top, tabW, tabH + rect.Height * 0.18f), radius);
                FillRound(g, brush, new RectangleF(rect.Left, bodyTop, rect.Width, rect.Bottom - bodyTop), radius);
            }
        }

        public static void DrawCopyGlyph(Graphics g, RectangleF rect, Color color)
        {
            using (Pen pen = new Pen(color, Math.Max(1.1f, rect.Height * 0.075f)))
            {
                pen.LineJoin = LineJoin.Round;
                float x = rect.Left + rect.Width * 0.16f;
                float y = rect.Top + rect.Height * 0.12f;
                float w = rect.Width * 0.58f;
                float h = rect.Height * 0.58f;
                float r = rect.Width * 0.14f;
                DrawRound(g, pen, new RectangleF(x, y, w, h), r);
                DrawRound(g, pen, new RectangleF(x + rect.Width * 0.18f, y + rect.Height * 0.20f, w, h), r);
            }
        }

        public static void DrawPlus(Graphics g, RectangleF rect, Color color, float thickness)
        {
            using (Pen pen = new Pen(color, thickness))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = rect.Left + rect.Width / 2f;
                float cy = rect.Top + rect.Height / 2f;
                float arm = rect.Width * 0.28f;
                g.DrawLine(pen, cx - arm, cy, cx + arm, cy);
                g.DrawLine(pen, cx, cy - arm, cx, cy + arm);
            }
        }

        public static void DrawSortArrow(Graphics g, float x, float cy, bool up, Color color)
        {
            using (Pen pen = new Pen(color, 1.5f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (up)
                {
                    g.DrawLines(pen, new PointF[]
                    {
                        new PointF(x, cy + 2.2f), new PointF(x + 3.4f, cy - 1.6f), new PointF(x + 6.8f, cy + 2.2f)
                    });
                }
                else
                {
                    g.DrawLines(pen, new PointF[]
                    {
                        new PointF(x, cy - 2.2f), new PointF(x + 3.4f, cy + 1.6f), new PointF(x + 6.8f, cy - 2.2f)
                    });
                }
            }
        }

        public static void DrawSwitch(Graphics g, RectangleF rect, bool on)
        {
            float radius = rect.Height / 2f;
            Color track = on
                ? Color.FromArgb(52, 199, 89)
                : Color.FromArgb(209, 209, 214);
            FillRound(g, new SolidBrush(track), rect, radius);
            float knob = rect.Height - 2f;
            float knobX = on ? rect.Right - knob - 1f : rect.Left + 1f;
            RectangleF knobRect = new RectangleF(knobX, rect.Top + 1f, knob, knob);
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(35, 0, 0, 0)))
            {
                g.FillEllipse(shadow, new RectangleF(knobRect.X, knobRect.Y + 0.8f, knobRect.Width, knobRect.Height));
            }
            g.FillEllipse(Brushes.White, knobRect);
        }

        public static void DrawTrafficLight(Graphics g, RectangleF rect, int kind, bool showGlyph, bool hovered)
        {
            Color fill;
            Color edge;
            if (kind == 0)
            {
                fill = Color.FromArgb(255, 95, 87);
                edge = Color.FromArgb(224, 68, 62);
            }
            else if (kind == 1)
            {
                fill = Color.FromArgb(254, 188, 46);
                edge = Color.FromArgb(220, 160, 40);
            }
            else
            {
                fill = Color.FromArgb(40, 200, 64);
                edge = Color.FromArgb(31, 175, 52);
            }
            if (hovered)
            {
                fill = ControlPaint.Light(fill, 0.12f);
            }
            using (SolidBrush brush = new SolidBrush(fill))
            {
                g.FillEllipse(brush, rect);
            }
            using (Pen pen = new Pen(edge, 0.8f))
            {
                g.DrawEllipse(pen, rect);
            }

            if (!showGlyph) return;

            Color glyph = Color.FromArgb(130, 0, 0, 0);
            float cx = rect.Left + rect.Width / 2f;
            float cy = rect.Top + rect.Height / 2f;
            float a = rect.Width * 0.18f;
            using (Pen pen = new Pen(glyph, 1.25f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                if (kind == 0)
                {
                    g.DrawLine(pen, cx - a, cy - a, cx + a, cy + a);
                    g.DrawLine(pen, cx - a, cy + a, cx + a, cy - a);
                }
                else if (kind == 1)
                {
                    g.DrawLine(pen, cx - a, cy, cx + a, cy);
                }
                else
                {
                    g.DrawLine(pen, cx - a, cy, cx + a, cy);
                    g.DrawLine(pen, cx, cy - a, cx, cy + a);
                }
            }
        }

        public static void DrawCheck(Graphics g, RectangleF rect, Color color)
        {
            using (Pen pen = new Pen(color, Math.Max(1.4f, rect.Height * 0.12f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(rect.Left + rect.Width * 0.20f, rect.Top + rect.Height * 0.52f),
                    new PointF(rect.Left + rect.Width * 0.42f, rect.Top + rect.Height * 0.74f),
                    new PointF(rect.Left + rect.Width * 0.80f, rect.Top + rect.Height * 0.28f)
                });
            }
        }
    }

    internal sealed class MacContextMenuStrip : ContextMenuStrip
    {
        private static readonly Color MenuSurface = Color.FromArgb(255, 255, 254);

        public MacContextMenuStrip()
        {
            BackColor = MenuSurface;
            DoubleBuffered = true;
            Opacity = 1.0;
            AllowTransparency = false;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(MenuSurface);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(MenuSurface);
            base.OnPaint(e);
        }
    }

    internal sealed class MacColorTable : ProfessionalColorTable
    {
        private static readonly Color MenuSurface = Color.FromArgb(255, 255, 254);

        public override Color ToolStripDropDownBackground { get { return MenuSurface; } }
        public override Color ImageMarginGradientBegin { get { return MenuSurface; } }
        public override Color ImageMarginGradientMiddle { get { return MenuSurface; } }
        public override Color ImageMarginGradientEnd { get { return MenuSurface; } }
        public override Color MenuBorder { get { return Theme.Separator; } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color MenuItemSelected { get { return Theme.Accent; } }
        public override Color SeparatorDark { get { return Theme.Separator; } }
        public override Color SeparatorLight { get { return Theme.Separator; } }
    }

    internal sealed class MacMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly Func<float> _scale;

        public MacMenuRenderer(Func<float> scale)
            : base(new MacColorTable())
        {
            _scale = scale;
            RoundedEdges = false;
        }

        // Insets follow the window's DPI; fixed pixel values drift out of line
        // with the text column on scaled displays.
        private int Px(float value)
        {
            float scale = _scale == null ? 1f : _scale();
            if (scale <= 0.1f) scale = 1f;
            return (int)Math.Round(value * scale);
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(255, 255, 254)))
            {
                e.Graphics.FillRectangle(brush, e.ToolStrip.ClientRectangle);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            // The rounded Region clips the menu; a hairline is drawn by the owner.
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            int inset = Px(4);
            float radius = 7f * (_scale == null ? 1f : _scale());
            Rectangle bounds = new Rectangle(inset, 1, e.Item.Width - inset * 2, e.Item.Height - 2);
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Theme.Round(bounds, radius))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(26, Theme.Accent)))
            {
                e.Graphics.FillPath(brush, path);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            ToolStripMenuItem menuItem = e.Item as ToolStripMenuItem;
            // The shortcut label is painted through this same callback and sits
            // in the right column. Position tells it apart from a real label:
            // the English "Delete" row has the same text for both.
            bool shortcut = menuItem != null && menuItem.ShowShortcutKeys &&
                            !string.IsNullOrEmpty(menuItem.ShortcutKeyDisplayString) &&
                            string.Equals(e.Text, menuItem.ShortcutKeyDisplayString, StringComparison.Ordinal) &&
                            e.TextRectangle.X > e.Item.Width / 2;
            if (!e.Item.Enabled) e.TextColor = Theme.TextTertiary;
            else if (shortcut) e.TextColor = Color.FromArgb(142, 142, 148);
            else e.TextColor = Theme.TextPrimary;
            e.TextFormat |= TextFormatFlags.NoPrefix;
            // GDI centres the font's line box, not the glyphs: with this face the
            // characters sit visibly above the row centre and the icon next to
            // them. Nudge the text down to the optical centre.
            Rectangle textBounds = e.TextRectangle;
            textBounds.Y += Px(5);
            e.TextRectangle = textBounds;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            if (e.Image == null) return;
            if (!e.Item.Enabled)
            {
                ControlPaint.DrawImageDisabled(e.Graphics, e.Image,
                    e.ImageRectangle.X, e.ImageRectangle.Y, Color.White);
                return;
            }
            base.OnRenderItemImage(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            // The rule starts under the text column, past the icons, and ends
            // inside the same right margin as the shortcut text.
            int left = Px(35);
            int right = e.Item.Width - Px(14);
            if (right - left < 8) return;
            using (Pen pen = new Pen(Color.FromArgb(233, 233, 238), 1f))
            {
                e.Graphics.DrawLine(pen, left, y, right, y);
            }
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color color = e.Item.Selected ? Color.White : Theme.Accent;
            Theme.DrawCheck(e.Graphics, new RectangleF(e.ImageRectangle.X + 3, e.ImageRectangle.Y + 3,
                e.ImageRectangle.Width - 6, e.ImageRectangle.Height - 6), color);
        }
    }
}