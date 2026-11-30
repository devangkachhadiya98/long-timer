using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace LongTimer
{
    static class UI
    {
        public static readonly Color Green = Color.FromArgb(31, 43, 65), Paper = Color.FromArgb(242, 245, 250), Muted = Color.FromArgb(111, 122, 144), Navy = Color.FromArgb(22, 32, 52), Line = Color.FromArgb(228, 234, 242);
        public static Color Teal = Color.FromArgb(16, 126, 116);
        public static Color BrightAccent
        {
            get
            {
                return Blend(Teal, Color.White, 78);
            }
        }
        internal static Color CaptionColor
        {
            get
            {
                return Blend(Navy, Teal, 18);
            }
        }

        static Color Blend(Color from, Color to, int percent)
        {
            int rest = 100 - percent;
            return Color.FromArgb((from.R * rest + to.R * percent) / 100, (from.G * rest + to.G * percent) / 100, (from.B * rest + to.B * percent) / 100);
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        internal static void MatchTitleBar(Form window)
        {
            if (!window.IsHandleCreated)
                return;
            int caption = ColorTranslator.ToWin32(CaptionColor), text = ColorTranslator.ToWin32(TimerOverviewCard.BrightText);
            DwmSetWindowAttribute(window.Handle, 35, ref caption, 4);
            DwmSetWindowAttribute(window.Handle, 36, ref text, 4);
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Button Button(string text, EventHandler click)
        {
            var b = new SoftButton { Text = text };
            b.Click += click;
            return b;
        }
        public static Button Primary(string text, EventHandler click)
        {
            var b = (SoftButton)Button(text, click);
            b.Primary = true;
            return b;
        }
        public static Label Label(string text, int size)
        {
            return new Label { Text = text, UseMnemonic = false, AutoSize = true, Font = new Font("Segoe UI", size, size >= 16 ? FontStyle.Bold : FontStyle.Regular), ForeColor = size <= 10 ? Muted : Green, Margin = new Padding(0, 7, 0, 7) };
        }
        public static FlowLayoutPanel Row(params Control[] cs)
        {
            var f = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Padding = new Padding(0), Margin = new Padding(0, 0, 0, 6) };
            f.Controls.AddRange(cs);
            return f;
        }

        public static void FitDialogToStack(Form dialog, FlowLayoutPanel stack)
        {
            if (!dialog.Visible)
                return;
            stack.PerformLayout();
            int content = 0;
            foreach (Control control in stack.Controls)
                if (control.Visible)
                    content = Math.Max(content, control.Bottom + control.Margin.Bottom);
            int visibleSpace = Screen.FromControl(dialog).WorkingArea.Height - (dialog.Height - dialog.ClientSize.Height) - 40;
            dialog.ClientSize = new Size(dialog.ClientSize.Width, Math.Min(visibleSpace, content + dialog.Padding.Vertical + 10));
        }

        public static FlowLayoutPanel Stack()
        {
            return new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = Padding.Empty };
        }
        public static NumericUpDown Number(decimal max, decimal value, int width)
        {
            return new NumericUpDown { Minimum = 0, Maximum = max, Value = value, Width = width, ThousandsSeparator = true, Font = new Font("Segoe UI", 12), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.FromArgb(247, 249, 252), ForeColor = Green, Margin = new Padding(0, 4, 10, 0) };
        }

        public static Control Field(string caption, Control input, int width)
        {
            var p = new Panel { Width = width, Height = 69, Margin = new Padding(0, 0, 10, 8) };
            var l = Label(caption, 9);
            l.Location = new Point(0, 0);
            input.Location = new Point(0, 29);
            input.Width = width;
            input.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            p.Controls.Add(l);
            p.Controls.Add(input);
            input.AccessibleName = caption;
            return p;
        }

        public static Card Card()
        {
            return new Card();
        }

        public static DataGridView Grid(params string[] columns)
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Line,
                AutoGenerateColumns = false,
                EnableHeadersVisualStyles = false,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                ColumnHeadersHeight = 40,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            };
            g.RowTemplate.Height = 51;
            g.DefaultCellStyle.Font = new Font("Segoe UI", 10);
            g.DefaultCellStyle.Padding = new Padding(9, 3, 4, 3);
            g.DefaultCellStyle.ForeColor = Green;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(227, 244, 240);
            g.DefaultCellStyle.SelectionForeColor = Teal;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 253);
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(9, 0, 0, 0);
            foreach (string c in columns)
                g.Columns.Add(c, c);
            return g;
        }

        public static void Icon(Graphics g, string kind, Rectangle r, Color color)
        {
            using (var pen = new Pen(color, 1.8f))
            {
                float x = r.X, y = r.Y, w = r.Width, h = r.Height;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (kind == "Timers" || kind == "Stopwatch" || kind == "Clock")
                {
                    g.DrawEllipse(pen, x + 2, y + 3, w - 4, h - 5);
                    g.DrawLine(pen, x + w / 2, y + h / 2, x + w / 2, y + 7);
                    g.DrawLine(pen, x + w / 2, y + h / 2, x + w - 6, y + h / 2 + 2);
                    if (kind == "Stopwatch")
                        g.DrawLine(pen, x + 8, y, x + w - 8, y);
                }
                else if (kind == "Reminders")
                {
                    g.DrawArc(pen, x + 5, y + 3, w - 10, h - 8, 180, 180);
                    g.DrawLine(pen, x + 5, y + h / 2, x + 3, y + h - 5);
                    g.DrawLine(pen, x + w - 5, y + h / 2, x + w - 3, y + h - 5);
                    g.DrawLine(pen, x + 3, y + h - 5, x + w - 3, y + h - 5);
                    g.DrawArc(pen, x + 9, y + h - 6, w - 18, 5, 0, 180);
                }
                else if (kind == "Trackers")
                {
                    g.DrawRectangle(pen, x + 3, y + 6, w - 6, h - 8);
                    g.DrawRectangle(pen, x + 8, y + 2, w - 16, 4);
                    g.DrawLine(pen, x + 3, y + h / 2, x + w - 3, y + h / 2);
                }
                else if (kind == "Activity")
                {
                    g.DrawLines(pen, new[] { new PointF(x + 1, y + h / 2), new PointF(x + 6, y + h / 2), new PointF(x + 10, y + 4), new PointF(x + 15, y + h - 3), new PointF(x + 19, y + h / 2), new PointF(x + w, y + h / 2) });
                }
                else
                {
                    g.DrawEllipse(pen, x + 4, y + 4, w - 8, h - 8);
                    g.DrawEllipse(pen, x + 9, y + 9, w - 18, h - 18);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4;
                        g.DrawLine(pen, (float)(x + w / 2 + Math.Cos(a) * (w / 2 - 4)), (float)(y + h / 2 + Math.Sin(a) * (h / 2 - 4)), (float)(x + w / 2 + Math.Cos(a) * w / 2), (float)(y + h / 2 + Math.Sin(a) * h / 2));
                    }
                }
            }
        }
    }

    class SoftButton : Button
    {
        bool hover, down;
        public bool Primary, DropArrow, DarkSurface;

        public SoftButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoSize = true;
            MinimumSize = new Size(86, 38);
            Padding = new Padding(17, 7, 17, 7);
            Margin = new Padding(0, 0, 8, 5);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 10, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            hover = down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            down = true;
            Invalidate();
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            down = false;
            Invalidate();
            base.OnMouseUp(e);
        }
        protected override bool IsInputKey(Keys keyData)
        {
            return (DropArrow && (keyData & Keys.KeyCode) == Keys.Down) || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (DropArrow && e.KeyCode == Keys.Down)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                PerformClick();
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent == null ? UI.Paper : Parent.BackColor);
            if (Width < 22 || Height < 22)
                return;
            Color bg = Primary ? (down ? ControlPaint.Dark(UI.Teal, .12f) : hover ? ControlPaint.Light(UI.Teal, .12f) : UI.Teal) :
             DarkSurface ? (hover ? WorkspaceMenu.DarkHover : WorkspaceMenu.DarkButton) :
             hover ? WorkspaceMenu.LightHover : Color.FromArgb(238, 242, 248);
            if (!Enabled)
                bg = DarkSurface ? TimerOverviewCard.Surface : Color.FromArgb(235, 238, 243);
            Color text = DarkSurface ? (Enabled ? TimerOverviewCard.BrightText : TimerOverviewCard.Caption) : !Enabled ? UI.Muted : Primary ? Color.White : UI.Green;
            using (var path = UI.Round(new RectangleF(1, 1, Width - 3, Height - 3), 9))
            using (var brush = new SolidBrush(bg))
            {
                g.FillPath(brush, path);
                if (DarkSurface || DropArrow)
                {
                    using (var edge = new Pen(DarkSurface ? WorkspaceMenu.DarkEdge : Color.FromArgb(217, 227, 238)))
                        g.DrawPath(edge, path);
                }
            }
            const TextFormatFlags format = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (DropArrow)
            {
                int inset = Math.Max(10, Font.Height / 2);
                int glyph = Math.Max(4, Font.Height / 4);
                var textBounds = new Rectangle(inset, 0, Math.Max(1, Width - inset * 2 - glyph * 3), Height);
                TextRenderer.DrawText(g, Text, Font, textBounds, text, format | TextFormatFlags.Left | TextFormatFlags.NoPadding);
                float x = Width - inset - glyph, y = Height / 2f;
                using (var stroke = new Pen(text, Math.Max(1.3f, glyph / 3f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(stroke, new[] { new PointF(x - glyph, y - glyph / 3f), new PointF(x, y + glyph / 2f), new PointF(x + glyph, y - glyph / 3f) });
            }
            else
                TextRenderer.DrawText(g, Text, Font, ClientRectangle, text, format | TextFormatFlags.HorizontalCenter);
            if (Focused)
            {
                using (var path = UI.Round(new RectangleF(4, 4, Width - 9, Height - 10), 6))
                using (var pen = new Pen(Primary || DarkSurface ? Color.White : UI.Teal))
                {
                    pen.DashStyle = DashStyle.Dot;
                    g.DrawPath(pen, path);
                }
            }
        }
    }

    class Card : Panel
    {
        public Card()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
            Padding = new Padding(20);
            Margin = new Padding(0, 0, 0, 14);
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(UI.Paper);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shadow = UI.Round(new RectangleF(1, 3, Width - 3, Height - 4), 15))
            using (var b = new SolidBrush(Color.FromArgb(223, 230, 240)))
                e.Graphics.FillPath(b, shadow);
            using (var p = UI.Round(new RectangleF(0, 0, Width - 2, Height - 4), 15))
            {
                using (var b = new SolidBrush(Color.White))
                    e.Graphics.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(232, 237, 244)))
                    e.Graphics.DrawPath(pen, p);
            }
        }
    }

    sealed class TimerOverviewCard : Card
    {
        public static readonly Color Surface = Color.FromArgb(24, 38, 55);
        public static readonly Color BrightText = Color.FromArgb(244, 248, 252);
        public static readonly Color Caption = Color.FromArgb(183, 201, 219);
        public TimerOverviewCard()
        {
            SetStyle(ControlStyles.ResizeRedraw, true);
            BackColor = Surface;
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(UI.Paper);
            if (Width < 20 || Height < 20)
                return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = UI.Round(new RectangleF(0, 0, Width - 1, Height - 1), 15))
            using (var fill = new SolidBrush(Surface))
                e.Graphics.FillPath(fill, path);
        }
    }

    sealed class FittedClockLabel : Label
    {
        public FittedClockLabel()
        {
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer, true);
            UseMnemonic = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var bounds = ClientRectangle;
            if (bounds.Width < 12 || bounds.Height < 12 || String.IsNullOrEmpty(Text))
                return;
            const TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
            Size natural = TextRenderer.MeasureText(e.Graphics, Text, Font, new Size(int.MaxValue, int.MaxValue), flags);
            float factor = Math.Min(1, Math.Min((bounds.Width - 5) / (float)Math.Max(1, natural.Width), (bounds.Height - 4) / (float)Math.Max(1, natural.Height)));
            var align = TextAlign == ContentAlignment.MiddleCenter ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left;
            using (var sized = new Font(Font.FontFamily, Math.Max(10, Font.Size * factor), Font.Style))
                TextRenderer.DrawText(e.Graphics, Text, sized, bounds, ForeColor, flags | align);
        }
    }

    sealed class CountdownTrack : Control
    {
        CountdownMilestones milestones;
        double position;
        int next = -1;

        public CountdownTrack()
        {
            DoubleBuffered = true;
            BackColor = TimerOverviewCard.Surface;
            SetStyle(ControlStyles.ResizeRedraw, true);
            AccessibleRole = AccessibleRole.ProgressBar;
        }

        public string UpdateProgress(long durationTicks, TimeSpan remaining)
        {
            if (durationTicks <= 0)
                return "";
            if (milestones == null || milestones.Duration.Ticks != durationTicks)
            {
                milestones = new CountdownMilestones(TimeSpan.FromTicks(durationTicks));
                Invalidate();
            }
            double fraction = milestones.Position(remaining);
            int upcoming = milestones.NextIndex(remaining);
            if (position != fraction || next != upcoming)
            {
                position = fraction;
                next = upcoming;
                Invalidate();
            }
            string caption = next < 0 ? "Finish reached" : "Next milestone  ·  " + CountdownMilestones.Name(milestones.Checkpoints[next], false);
            AccessibleDescription = caption;
            return caption;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (milestones == null || Width < 40 || Height < 8)
                return;
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float scale = Math.Max(1, graphics.DpiX / 96f), radius = 3 * scale;
            float start = radius + 2, end = Width - start, y = radius + 3 * scale;
            using (var rail = new Pen(Color.FromArgb(70, 90, 112), 2 * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var fill = new Pen(UI.BrightAccent, 2 * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var filled = new SolidBrush(UI.BrightAccent))
            using (var future = new SolidBrush(Color.FromArgb(110, 133, 155)))
            using (var background = new SolidBrush(BackColor))
            {
                graphics.DrawLine(rail, start, y, end, y);
                if (position > 0)
                    graphics.DrawLine(fill, start, y, At(position, start, end), y);
                graphics.FillEllipse(filled, start - radius, y - radius, radius * 2, radius * 2);
                for (int i = 0; i < milestones.Checkpoints.Length; i++)
                {
                    float x = At(milestones.Position(milestones.Checkpoints[i]), start, end);
                    var dot = new RectangleF(x - radius, y - radius, radius * 2, radius * 2);
                    graphics.FillEllipse(i == next ? background : next < 0 || i < next ? filled : future, dot);
                    if (i == next)
                        graphics.DrawEllipse(fill, dot);
                }
            }
            DrawLabels(graphics, start, end, (int)Math.Ceiling(y + radius + 3 * scale));
        }

        float At(double fraction, float start, float end)
        {
            return start + (float)(fraction * (end - start));
        }

        void DrawLabels(Graphics graphics, float start, float end, int top)
        {
            const TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            int leftLimit = TextRenderer.MeasureText(graphics, "Start", Font, Size.Empty, flags).Width + 6;
            int finishWidth = TextRenderer.MeasureText(graphics, "Finish", Font, Size.Empty, flags).Width;
            int finishLeft = Width - finishWidth;
            TextRenderer.DrawText(graphics, "Start", Font, new Point(0, top), TimerOverviewCard.Caption, flags);
            TextRenderer.DrawText(graphics, "Finish", Font, new Point(finishLeft, top), next < 0 || next == milestones.Checkpoints.Length - 1 ? UI.BrightAccent : TimerOverviewCard.Caption, flags);
            for (int i = 0; i < milestones.Checkpoints.Length - 1; i++)
            {
                var checkpoint = milestones.Checkpoints[i];
                string label = CountdownMilestones.Name(checkpoint, true) + " left";
                int width = TextRenderer.MeasureText(graphics, label, Font, Size.Empty, flags).Width;
                int left = (int)Math.Round(At(milestones.Position(checkpoint), start, end)) - width / 2;
                if (left < leftLimit || left + width + 6 > finishLeft)
                    continue;
                TextRenderer.DrawText(graphics, label, Font, new Point(left, top), i == next ? UI.BrightAccent : TimerOverviewCard.Caption, flags);
                leftLimit = left + width + 6;
            }
        }
    }

    class SideNav : Button
    {
        public bool Selected;
        public string Kind;

        public SideNav(string text, string kind)
        {
            Text = text;
            Kind = kind;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Height = 48;
            Dock = DockStyle.Top;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 11);
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(UI.Navy);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Selected)
            {
                using (var p = UI.Round(new RectangleF(8, 3, Width - 16, Height - 6), 10))
                using (var b = new SolidBrush(Color.FromArgb(45, 64, 84)))
                    g.FillPath(b, p);
                using (var b = new SolidBrush(UI.BrightAccent))
                    g.FillRectangle(b, 8, 16, 3, 16);
            }
            UI.Icon(g, Kind, new Rectangle(24, 13, 22, 22), Selected ? UI.BrightAccent : Color.FromArgb(141, 158, 184));
            TextRenderer.DrawText(g, Text, Font, new Rectangle(58, 0, Width - 62, Height), Selected ? Color.White : Color.FromArgb(175, 190, 212), TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            if (Focused)
                ControlPaint.DrawFocusRectangle(g, new Rectangle(10, 5, Width - 20, Height - 10), Color.White, UI.Navy);
        }
    }

    class WorkspaceTabs : TabControl
    {
        public WorkspaceTabs()
        {
            Appearance = TabAppearance.FlatButtons;
            ItemSize = new Size(0, 1);
            SizeMode = TabSizeMode.Fixed;
            Multiline = true;
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x1328 && !DesignMode)
            {
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }
    }

    class ToggleCheck : CheckBox
    {
        public ToggleCheck()
        {
            AutoSize = false;
            Size = new Size(680, 46);
            Font = new Font("Segoe UI", 10);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = UI.Round(new RectangleF(0, 13, 38, 21), 10))
            using (var b = new SolidBrush(Checked ? UI.Teal : Color.FromArgb(205, 214, 227)))
                g.FillPath(b, p);
            using (var b = new SolidBrush(Color.White))
                g.FillEllipse(b, Checked ? 20 : 3, 16, 15, 15);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(52, 0, Width - 54, Height), UI.Green, TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            if (Focused)
                ControlPaint.DrawFocusRectangle(g, new Rectangle(46, 3, Width - 48, Height - 6));
        }
    }

    class ClockFace : Control
    {
        public ClockFace()
        {
            DoubleBuffered = true;
            Size = new Size(240, 240);
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = Width / 2f, cy = Height / 2f, r = Math.Min(cx, cy) - 12;
            using (var b = new SolidBrush(Color.FromArgb(242, 247, 250)))
                g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
            for (int i = 0; i < 60; i++)
            {
                double a = i * Math.PI / 30 - Math.PI / 2;
                float inside = r - (i % 5 == 0 ? 15 : 7);
                using (var p = new Pen(i % 5 == 0 ? UI.Green : UI.Line, i % 5 == 0 ? 2 : 1))
                    g.DrawLine(p, (float)(cx + Math.Cos(a) * inside), (float)(cy + Math.Sin(a) * inside), (float)(cx + Math.Cos(a) * (r - 2)), (float)(cy + Math.Sin(a) * (r - 2)));
            }
            var now = DateTime.Now;
            Hand(g, cx, cy, r * .49, (now.Hour % 12 + now.Minute / 60.0) * Math.PI / 6, UI.Green, 6);
            Hand(g, cx, cy, r * .72, (now.Minute + now.Second / 60.0) * Math.PI / 30, UI.Green, 4);
            Hand(g, cx, cy, r * .8, now.Second * Math.PI / 30, UI.Teal, 2);
            using (var b = new SolidBrush(UI.Teal))
                g.FillEllipse(b, cx - 5, cy - 5, 10, 10);
        }

        void Hand(Graphics g, float x, float y, double length, double a, Color c, float width)
        {
            using (var p = new Pen(c, width))
            {
                p.EndCap = LineCap.Round;
                g.DrawLine(p, x, y, (float)(x + Math.Sin(a) * length), (float)(y - Math.Cos(a) * length));
            }
        }
    }
}
