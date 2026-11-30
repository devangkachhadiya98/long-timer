using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LongTimer
{
    sealed class WorkspaceMenu : ContextMenuStrip
    {
        readonly float scale;
        readonly bool dark;
        readonly Font menuFont;
        internal static readonly Color DarkButton = Color.FromArgb(38, 56, 76);
        internal static readonly Color DarkHover = Color.FromArgb(52, 74, 98);
        internal static readonly Color DarkEdge = Color.FromArgb(68, 90, 113);
        internal static readonly Color LightHover = Color.FromArgb(232, 239, 247);

        public WorkspaceMenu(bool dark, float scale, int minimumWidth)
        {
            this.scale = scale;
            this.dark = dark;
            menuFont = new Font("Segoe UI", 10);
            Font = menuFont;
            Padding = new Padding(Pixels(6));
            MinimumSize = new Size(minimumWidth, 0);
            ShowImageMargin = false;
            ShowCheckMargin = false;
            ForeColor = dark ? TimerOverviewCard.BrightText : UI.Green;
            BackColor = dark ? DarkButton : Color.White;
            Renderer = new WorkspaceMenuPainter(dark, scale);
        }

        int Pixels(float size)
        {
            return (int)Math.Round(size * scale);
        }

        public ToolStripMenuItem AddAction(string text, EventHandler action, bool selected = false, bool destructive = false)
        {
            var item = new ToolStripMenuItem(text, null, action)
            {
                Checked = selected,
                Padding = new Padding(0, Pixels(7), 0, Pixels(7)),
                ForeColor = destructive ? Color.FromArgb(158, 47, 56) : ForeColor,
                AutoToolTip = false
            };
            Items.Add(item);
            int width = TextRenderer.MeasureText(text, Font).Width + Pixels(dark ? 63 : 42);
            if (width > MinimumSize.Width)
                MinimumSize = new Size(width, 0);
            return item;
        }

        public void AddDivider()
        {
            Items.Add(new ToolStripSeparator { Margin = new Padding(0, Pixels(3), 0, Pixels(3)) });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && menuFont != null)
                menuFont.Dispose();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            float radius = Pixels(10);
            if (radius < 1 || Width < 2 * radius || Height < 2 * radius)
                return;
            using (var path = UI.Round(new RectangleF(0, 0, Width, Height), radius))
            {
                var old = Region;
                Region = new Region(path);
                if (old != null)
                    old.Dispose();
            }
        }

        sealed class WorkspaceMenuPainter : ToolStripRenderer
        {
            readonly bool dark;
            readonly float scale;
            readonly Color edge;

            public WorkspaceMenuPainter(bool dark, float scale)
            {
                this.dark = dark;
                this.scale = scale;
                edge = dark ? DarkEdge : Color.FromArgb(211, 222, 234);
            }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                e.Graphics.Clear(e.ToolStrip.BackColor);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                var bounds = e.ToolStrip.ClientRectangle;
                bounds.Inflate(-1, -1);
                if (bounds.Width <= 20 * scale || bounds.Height <= 20 * scale)
                    return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = UI.Round(bounds, 9 * scale))
                using (var stroke = new Pen(edge))
                    e.Graphics.DrawPath(stroke, path);
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                var item = (ToolStripMenuItem)e.Item;
                var bounds = new RectangleF(1, 1, item.Width - 2, item.Height - 2);
                if (bounds.Width <= 12 * scale || bounds.Height <= 12 * scale)
                    return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                if (item.Selected || item.Checked)
                {
                    Color fill = dark ? (item.Selected ? DarkHover : Color.FromArgb(46, 66, 88)) : LightHover;
                    using (var path = UI.Round(bounds, 6 * scale))
                    using (var brush = new SolidBrush(fill))
                        e.Graphics.FillPath(brush, path);
                }
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                var item = (ToolStripMenuItem)e.Item;
                int left = (int)Math.Round((dark ? 31 : 14) * scale);
                int right = (int)Math.Round(13 * scale);
                var area = new Rectangle(left, 0, Math.Max(1, item.Width - left - right), item.Height);
                TextRenderer.DrawText(e.Graphics, e.Text, item.Font, area, item.ForeColor,
                 TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                if (!item.Checked)
                    return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                float x = 15 * scale, y = e.Item.Height / 2f;
                using (var pen = new Pen(UI.BrightAccent, 1.5f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    e.Graphics.DrawLines(pen, new[] { new PointF(x - 4 * scale, y), new PointF(x - 1 * scale, y + 3 * scale), new PointF(x + 5 * scale, y - 3 * scale) });
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int y = e.Item.Height / 2;
                using (var stroke = new Pen(edge))
                    e.Graphics.DrawLine(stroke, 6 * scale, y, e.Item.Width - 6 * scale, y);
            }
        }
    }
}
