using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LongTimer
{
    internal sealed partial class TimerPopup
    {
        PopupLayout widgetLayout;
        bool Tiny
        {
            get
            {
                return widgetLayout == PopupLayout.Tiny;
            }
        }
        bool Large
        {
            get
            {
                return widgetLayout == PopupLayout.LargeDigits;
            }
        }
        bool IsStopwatch
        {
            get
            {
                return readStopwatch != null;
            }
        }
        const int OuterInset = 4, SideInset = 14, ButtonWidth = 28, ButtonGap = 5, ButtonCount = 4;
        readonly float overlayScale;
        internal float OverlayScale
        {
            get
            {
                return overlayScale;
            }
        }
        internal PopupLayout Preset
        {
            get
            {
                return widgetLayout;
            }
        }
        int PresetWidth
        {
            get
            {
                return Tiny ? 312 : Large ? 392 : 328;
            }
        }
        int RowHeight
        {
            get
            {
                return Tiny ? 56 : Large ? 118 : 88;
            }
        }
        readonly List<Countdown> overlayTimers = new List<Countdown>();
        int backgroundOpacity, firstRow, hovered = -1, hoveredButton = -1;
        DateTime snapshot;
        Action<string> overlayToggle, overlayExtend;
        Action overlayOpen;
        readonly Func<StopwatchReading> readStopwatch;
        readonly Action toggleStopwatch, markLap;
        StopwatchReading stopwatchReading;
        ContextMenuStrip overlayMenu;
        ToolTip overlayHelp;

        int VisibleRows
        {
            get
            {
                if (IsStopwatch)
                    return 1;
                Rectangle area = Screen.FromPoint(Location).WorkingArea;
                int capacity = Math.Max(1, ((int)(area.Height / overlayScale) - OuterInset * 2) / RowHeight);
                return Math.Min(overlayTimers.Count, Math.Min(6, capacity));
            }
        }

        void ConfigureOverlay(IList<Countdown> timers, Action<string> toggle, Action<string> extend, Action open, int opacity)
        {
            if (timers != null)
                overlayTimers.AddRange(timers);
            overlayToggle = toggle;
            overlayExtend = extend;
            overlayOpen = open;
            backgroundOpacity = Math.Max(30, Math.Min(100, opacity));
            snapshot = DateTime.UtcNow;
            if (IsStopwatch)
                stopwatchReading = readStopwatch();
            UpdateOverlayTitle();
            ResizeToPreset(false);
            overlayHelp = new ToolTip();
            EnableDrag(this);
            MouseMove += (o, e) =>
            {
                int row = HitRow(e.Location);
                int button = HitButton(row, e.Location);
                if (row == hovered && button == hoveredButton)
                    return;
                hovered = row;
                hoveredButton = button;
                Cursor = button >= 0 ? Cursors.Hand : Cursors.Default;
                overlayHelp.SetToolTip(this, row < 0 ? "" : button >= 0 ? ActionText(row, button) : RowName(row));
                PublishOverlay();
            };
            MouseLeave += (o, e) => { hovered = -1; hoveredButton = -1; Cursor = Cursors.Default; PublishOverlay(); };
            MouseDown += (o, e) =>
            {
                int row = HitRow(e.Location);
                if (row < 0)
                    return;
                if (e.Button == MouseButtons.Right)
                {
                    ShowRowMenu(row, e.Location);
                    return;
                }
                if (e.Button != MouseButtons.Left || HitButton(row, e.Location) < 0)
                    return;
                dragging = false;
                Capture = false;
                InvokeOverlayAction(e.Location);
            };
            MouseWheel += (o, e) =>
            {
                if (IsStopwatch)
                    return;
                firstRow = Math.Max(0, Math.Min(overlayTimers.Count - VisibleRows, firstRow - Math.Sign(e.Delta)));
                hovered = -1;
                hoveredButton = -1;
                PublishOverlay();
            };
            Disposed += (o, e) => { overlayHelp.Dispose(); if (overlayMenu != null) overlayMenu.Dispose(); };
        }

        int Scaled(int value)
        {
            return (int)Math.Round(value * overlayScale);
        }

        void ResizeToPreset(bool keepOnScreen)
        {
            Size size = new Size(Scaled(PresetWidth), Scaled(RowHeight * VisibleRows + OuterInset * 2));
            if (!IsStopwatch)
                firstRow = Math.Min(firstRow, overlayTimers.Count - VisibleRows);
            ClientSize = size;
            if (keepOnScreen && !Program.Rendering)
            {
                var area = Screen.FromPoint(Location).WorkingArea;
                Location = new Point(Math.Max(area.Left, Math.Min(Left, area.Right - size.Width)),
                 Math.Max(area.Top, Math.Min(Top, area.Bottom - size.Height)));
            }
            PublishOverlay();
        }

        internal void MoveToPresetPosition(Point point)
        {
            Location = point;
            ResizeToPreset(true);
        }

        internal void SetPreset(PopupLayout layout)
        {
            if (widgetLayout == layout)
                return;
            widgetLayout = layout;
            hovered = -1;
            hoveredButton = -1;
            ResizeToPreset(true);
            RaiseLayoutChanged();
        }

        int HitRow(Point at)
        {
            if (!ClientRectangle.Contains(at) || at.Y < Scaled(OuterInset))
                return -1;
            for (int row = 0; row < VisibleRows; row++)
                if (at.Y < Scaled(OuterInset + (row + 1) * RowHeight))
                    return firstRow + row;
            return -1;
        }

        Rectangle LogicalButtonBounds(int index, int button)
        {
            int y = OuterInset + (index - firstRow) * RowHeight + (Tiny ? (RowHeight - ButtonWidth) / 2 : 9);
            int left = PresetWidth - SideInset - ButtonCount * ButtonWidth - (ButtonCount - 1) * ButtonGap;
            return new Rectangle(left + button * (ButtonWidth + ButtonGap), y, ButtonWidth, ButtonWidth);
        }

        internal Rectangle ButtonBounds(int index, int button)
        {
            var logical = LogicalButtonBounds(index, button);
            return Rectangle.FromLTRB(Scaled(logical.Left), Scaled(logical.Top), Scaled(logical.Right), Scaled(logical.Bottom));
        }

        int HitButton(int row, Point at)
        {
            if (row < 0 || clickThrough)
                return -1;
            for (int i = 0; i < ButtonCount; i++)
                if (ButtonBounds(row, i).Contains(at))
                    return i;
            return -1;
        }

        internal bool InvokeOverlayAction(Point at)
        {
            int row = HitRow(at), button = HitButton(row, at);
            if (button < 0)
                return false;
            if (button == 3)
            {
                var anchor = ButtonBounds(row, button);
                OpenMenu(BuildSizeMenu(), new Point(anchor.Right, anchor.Bottom + 3), ToolStripDropDownDirection.BelowLeft);
            }
            else
                RunAction(row, button);
            return true;
        }

        internal ContextMenuStrip BuildSizeMenu()
        {
            var menu = new ContextMenuStrip();
            AddSizeOptions(menu.Items);
            return menu;
        }

        void AddSizeOptions(ToolStripItemCollection items)
        {
            foreach (PopupLayout choice in Enum.GetValues(typeof(PopupLayout)))
            {
                PopupLayout layout = choice;
                var item = new ToolStripMenuItem(PopupLayouts.Name(layout)) { Checked = layout == widgetLayout };
                item.Click += (o, e) => SetPreset(layout);
                items.Add(item);
            }
        }

        void OpenMenu(ContextMenuStrip menu, Point at, ToolStripDropDownDirection direction)
        {
            if (overlayMenu != null)
                overlayMenu.Dispose();
            overlayMenu = menu;
            menu.Show(this, at, direction);
        }

        void ShowRowMenu(int row, Point at)
        {
            var menu = new ContextMenuStrip();
            string timerId = IsStopwatch ? null : overlayTimers[row].Id;
            Action<int> act = button =>
            {
                int current = IsStopwatch ? 0 : overlayTimers.FindIndex(timer => timer.Id == timerId);
                if (current >= 0)
                    RunAction(current, button);
            };
            menu.Items.Add(ActionText(row, 0), null, (sender, args) => act(0));
            menu.Items.Add(ActionText(row, 1), null, (sender, args) => act(1)).Enabled = !IsStopwatch || stopwatchReading.Running;
            menu.Items.Add("Open " + (IsStopwatch ? "stopwatch" : "timers"), null, (sender, args) => overlayOpen());
            var size = new ToolStripMenuItem("Popup size");
            AddSizeOptions(size.DropDownItems);
            menu.Items.Add(size);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(ActionText(row, 2), null, (sender, args) => BeginInvoke((Action)(() => act(2))));
            if (!IsStopwatch && overlayTimers.Count > 1)
                menu.Items.Add("Close popup", null, (sender, args) => BeginInvoke((Action)Close));
            OpenMenu(menu, at, ToolStripDropDownDirection.BelowRight);
        }

        string RowName(int row)
        {
            return IsStopwatch ? "Stopwatch" : overlayTimers[row].Name;
        }

        string ActionText(int row, int button)
        {
            if (button == 0)
            {
                if (IsStopwatch)
                    return stopwatchReading.Running ? "Pause stopwatch" : "Start / resume stopwatch";
                return overlayTimers[row].ActionLabel;
            }
            if (button == 1)
                return IsStopwatch ? "Mark lap" : "Add 5 minutes";
            if (button == 2)
                return IsStopwatch || overlayTimers.Count == 1 ? "Hide popup" : "Hide this timer";
            return "Popup size";
        }

        void RunAction(int row, int button)
        {
            if (IsStopwatch)
            {
                if (button == 0)
                    toggleStopwatch();
                else if (button == 1)
                    markLap();
                else
                    Close();
                return;
            }
            if (row >= overlayTimers.Count)
                return;
            string id = overlayTimers[row].Id;
            if (button == 0)
                overlayToggle(id);
            else if (button == 1)
                overlayExtend(id);
            else
                HideTimer(id);
        }

        void HideTimer(string id)
        {
            overlayTimers.RemoveAll(timer => timer.Id == id);
            if (overlayTimers.Count == 0)
            {
                Close();
                return;
            }
            hovered = -1;
            hoveredButton = -1;
            ResizeToPreset(true);
            UpdateOverlayTitle();
            RaiseLayoutChanged();
        }

        void UpdateOverlayTitle()
        {
            Text = IsStopwatch ? "Stopwatch" : overlayTimers.Count == 1 ? overlayTimers[0].Name + " · Long Timer" : "Long Timer · " + overlayTimers.Count + " timers";
            AccessibleName = Text;
        }

        internal Bitmap CreateOverlayImage()
        {
            var image = new Bitmap(Math.Max(1, Width), Math.Max(1, Height), PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(image))
            {
                g.ScaleTransform(overlayScale, overlayScale);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                var bounds = new RectangleF(.5f, .5f, image.Width / overlayScale - 1, image.Height / overlayScale - 1);
                using (var shape = UI.Round(bounds, 12))
                using (var background = new SolidBrush(Color.FromArgb((int)Math.Round(backgroundOpacity * 2.55), UI.HeroSurface)))
                using (var border = new Pen(Color.FromArgb(145, UI.HeroBorder)))
                {
                    g.FillPath(background, shape);
                    g.DrawPath(border, shape);
                }
                using (var nameFont = new Font("Segoe UI", Tiny ? 13 : 15, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var countFont = new Font("Segoe UI Semibold", Tiny ? 22 : Large ? 42 : 31, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var detailFont = new Font("Segoe UI", Large ? 21 : 16, FontStyle.Regular, GraphicsUnit.Pixel))
                using (var white = new SolidBrush(UI.HeroBrightText))
                using (var soft = new SolidBrush(UI.HeroCaption))
                using (var format = new StringFormat(StringFormat.GenericTypographic)
                {
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap,
                    LineAlignment = StringAlignment.Center
                })
                {
                    for (int i = 0; i < VisibleRows; i++)
                    {
                        int index = firstRow + i, y = OuterInset + i * RowHeight;
                        var timer = IsStopwatch ? null : overlayTimers[index];
                        bool running = IsStopwatch ? stopwatchReading.Running : timer.Running;
                        if (i > 0)
                            using (var divider = new Pen(Color.FromArgb(110, UI.HeroDivider)))
                                g.DrawLine(divider, SideInset, y, PresetWidth - SideInset, y);
                        for (int button = 0; button < ButtonCount; button++)
                            PaintAction(g, LogicalButtonBounds(index, button), button, running, hovered == index && hoveredButton == button,
                             clickThrough || (IsStopwatch && button == 1 && !running), IsStopwatch);
                        float headerCenter = y + (Tiny ? 13 : 23);
                        Color stateColor = running ? UI.BrightAccent : timer != null && timer.Finished ? Color.FromArgb(167, 200, 255) : Color.FromArgb(249, 198, 128);
                        using (var status = new SolidBrush(stateColor))
                            g.FillEllipse(status, SideInset, headerCenter - 3, 6, 6);
                        int buttonLeft = LogicalButtonBounds(index, 0).Left;
                        float nameLeft = SideInset + 12;
                        g.DrawString(RowName(index), nameFont, soft, new RectangleF(nameLeft, headerCenter - 10, buttonLeft - nameLeft - 9, 20), format);
                        string headline, detail = "";
                        if (IsStopwatch)
                        {
                            headline = stopwatchReading.Time;
                            if (stopwatchReading.Laps > 0)
                                detail = stopwatchReading.Laps + (stopwatchReading.Laps == 1 ? " lap" : " laps");
                        }
                        else
                        {
                            var left = timer.Remaining(snapshot);
                            string clock = left.ToString(@"hh\:mm\:ss");
                            headline = left.Days == 0 ? clock : Tiny ? left.Days.ToString("N0") + "d  " + clock : left.Days.ToString("N0") + (left.Days == 1 ? " day" : " days");
                            if (left.Days > 0 && !Tiny)
                                detail = clock;
                        }
                        float right = Tiny ? buttonLeft - 9 : PresetWidth - SideInset;
                        float detailWidth = Tiny || detail.Length == 0 ? 0 : WidthOf(g, detail, detailFont);
                        float available = right - SideInset - (detailWidth > 0 ? detailWidth + 18 : 0);
                        float baseline = y + (Tiny ? 45 : Large ? 88 : 70);
                        float ratio = Math.Min(1, available / Math.Max(1, WidthOf(g, headline, countFont)));
                        using (var fitted = new Font(countFont.FontFamily, countFont.Size * ratio, countFont.Style, GraphicsUnit.Pixel))
                            DrawAtBaseline(g, headline, fitted, white, SideInset, baseline);
                        if (detailWidth > 0)
                            DrawAtBaseline(g, detail, detailFont, soft, right - detailWidth, baseline);
                    }
                }
            }
            return image;
        }

        static float WidthOf(Graphics g, string text, Font font)
        {
            return (float)Math.Ceiling(g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic).Width);
        }

        static void DrawAtBaseline(Graphics g, string text, Font font, Brush color, float x, float baseline)
        {
            float ascent = font.Size * font.FontFamily.GetCellAscent(font.Style) / font.FontFamily.GetEmHeight(font.Style);
            g.DrawString(text, font, color, new PointF(x, baseline - ascent), StringFormat.GenericTypographic);
        }

        static void PaintAction(Graphics graphics, Rectangle bounds, int button, bool running, bool highlighted, bool disabled, bool stopwatch)
        {
            var color = disabled ? UI.HeroCaption : UI.HeroBrightText;
            var fillBase = highlighted && !disabled ? UI.HeroButtonHover : UI.HeroButtonBg;
            using (var shape = UI.Round(bounds, 7))
            using (var background = new SolidBrush(Color.FromArgb(disabled ? 115 : 235, fillBase)))
            using (var edge = new Pen(Color.FromArgb(disabled ? 85 : 165, UI.HeroButtonEdge), 1f))
            {
                graphics.FillPath(background, shape);
                graphics.DrawPath(edge, shape);
            }
            float x = bounds.Left + bounds.Width / 2f, y = bounds.Top + bounds.Height / 2f;
            using (var pen = new Pen(color, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var brush = new SolidBrush(color))
            {
                if (button == 0 && running)
                {
                    graphics.DrawLine(pen, x - 2.4f, y - 4.6f, x - 2.4f, y + 4.6f);
                    graphics.DrawLine(pen, x + 2.4f, y - 4.6f, x + 2.4f, y + 4.6f);
                }
                else if (button == 0)
                {
                    graphics.FillPolygon(brush, new[] { new PointF(x - 3, y - 5), new PointF(x + 5, y), new PointF(x - 3, y + 5) });
                }
                else if (button == 1 && stopwatch)
                {
                    graphics.DrawLine(pen, x - 4, y + 5, x - 4, y - 5);
                    graphics.DrawLines(pen, new[] { new PointF(x - 4, y - 4), new PointF(x + 5, y - 4), new PointF(x + 2, y - 1), new PointF(x + 5, y + 2), new PointF(x - 4, y + 2) });
                }
                else if (button == 1)
                {
                    graphics.DrawLine(pen, x - 4.5f, y, x + 4.5f, y);
                    graphics.DrawLine(pen, x, y - 4.5f, x, y + 4.5f);
                }
                else if (button == 2)
                {
                    graphics.DrawLine(pen, x - 4.5f, y, x + 4.5f, y);
                }
                else
                {
                    graphics.DrawLine(pen, x - 5, y + 5, x + 5, y - 5);
                    graphics.DrawLines(pen, new[] { new PointF(x - 5, y), new PointF(x - 5, y + 5), new PointF(x, y + 5) });
                    graphics.DrawLines(pen, new[] { new PointF(x, y - 5), new PointF(x + 5, y - 5), new PointF(x + 5, y) });
                }
            }
        }

        internal bool PublishOverlay()
        {
            if (!IsHandleCreated || !Visible || (!IsStopwatch && overlayTimers.Count == 0))
                return false;
            using (var image = CreateOverlayImage())
                return LayeredSurface.Paint(Handle, image);
        }

        internal void RefreshStopwatch()
        {
            var reading = readStopwatch();
            if (reading.Time == stopwatchReading.Time && reading.Running == stopwatchReading.Running && reading.Laps == stopwatchReading.Laps)
                return;
            stopwatchReading = reading;
            PublishOverlay();
        }

        void RefreshOverlay(Dictionary<string, Countdown> active, DateTime now)
        {
            int previousRows = VisibleRows;
            int count = overlayTimers.RemoveAll(t => !active.ContainsKey(t.Id));
            if (overlayTimers.Count == 0)
            {
                Close();
                return;
            }
            for (int i = 0; i < overlayTimers.Count; i++)
                overlayTimers[i] = active[overlayTimers[i].Id];
            firstRow = Math.Min(firstRow, overlayTimers.Count - VisibleRows);
            if (hovered >= overlayTimers.Count)
                hovered = -1;
            snapshot = now;
            if (previousRows != VisibleRows)
                ResizeToPreset(true);
            if (count > 0)
            {
                UpdateOverlayTitle();
                RaiseLayoutChanged();
            }
            PublishOverlay();
        }

        static class LayeredSurface
        {
            [StructLayout(LayoutKind.Sequential)]
            struct Pair
            {
                public int X, Y;
            }
            [StructLayout(LayoutKind.Sequential)]
            struct BitmapInfo
            {
                public int Size, Width, Height; public short Planes, BitCount; public int Compression, ImageSize, XResolution, YResolution, Colors, ImportantColors;
            }
            [StructLayout(LayoutKind.Sequential, Pack = 1)]
            struct Blend
            {
                public byte Operation, Flags, Opacity, Alpha;
            }

            [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
            [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint usage, out IntPtr bits, IntPtr section, uint offset);
            [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr value);
            [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr value);
            [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
            [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destinationDc, IntPtr destination, ref Pair size, IntPtr sourceDc, ref Pair source, int key, ref Blend blend, int flags);

            public static bool Paint(IntPtr window, Bitmap image)
            {
                var dc = CreateCompatibleDC(IntPtr.Zero);
                if (dc == IntPtr.Zero)
                    return false;
                var info = new BitmapInfo { Size = 40, Width = image.Width, Height = -image.Height, Planes = 1, BitCount = 32 };
                IntPtr bits;
                var dib = CreateDIBSection(dc, ref info, 0, out bits, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero)
                {
                    DeleteDC(dc);
                    return false;
                }
                var previous = SelectObject(dc, dib);
                try
                {
                    var data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                    try
                    {
                        var row = new byte[image.Width * 4];
                        for (int y = 0; y < image.Height; y++)
                        {
                            Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), row, 0, row.Length);
                            Marshal.Copy(row, 0, IntPtr.Add(bits, y * row.Length), row.Length);
                        }
                    }
                    finally { image.UnlockBits(data); }
                    var dimensions = new Pair { X = image.Width, Y = image.Height };
                    var offset = new Pair();
                    var blend = new Blend { Opacity = 255, Alpha = 1 };
                    return UpdateLayeredWindow(window, IntPtr.Zero, IntPtr.Zero, ref dimensions, dc, ref offset, 0, ref blend, 2);
                }
                finally { SelectObject(dc, previous); DeleteObject(dib); DeleteDC(dc); }
            }
        }
    }
}
