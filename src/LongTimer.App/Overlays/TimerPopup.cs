using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LongTimer
{
    internal sealed partial class TimerPopup : Form
    {
        internal static readonly Color Surface = TimerOverviewCard.Surface;
        internal static readonly Color TimeColor = Color.FromArgb(237, 246, 252);
        readonly bool clickThrough;
        bool dragging;
        Point dragOrigin, windowOrigin;
        public event EventHandler LayoutChanged;
        void RaiseLayoutChanged()
        {
            if (LayoutChanged != null)
                LayoutChanged(this, EventArgs.Empty);
        }
        protected override bool ShowWithoutActivation
        {
            get
            {
                return true;
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                parameters.ExStyle |= 0x80000;
                if (clickThrough)
                    parameters.ExStyle |= 0x20 | 0x08000000;
                return parameters;
            }
        }

        public IEnumerable<string> Ids
        {
            get
            {
                return overlayTimers.Select(t => t.Id);
            }
        }

        public TimerPopup(IList<Countdown> timers, Action<string> toggle, Action<string> extend, Action open,
         PopupLayout layout = PopupLayout.Tiny, int opacityPercent = 100, bool passClicks = false)
         : this(timers, toggle, extend, open, layout, opacityPercent, passClicks, null, null, null) { }

        public TimerPopup(Func<StopwatchReading> read, Action toggle, Action lap, Action open, PopupLayout layout)
         : this(null, null, null, open, layout, 100, false, read, toggle, lap) { }

        TimerPopup(IList<Countdown> timers, Action<string> toggle, Action<string> extend, Action open,
         PopupLayout layout, int opacityPercent, bool passClicks, Func<StopwatchReading> read, Action watchToggle, Action lap)
        {
            clickThrough = passClicks;
            widgetLayout = layout;
            readStopwatch = read;
            toggleStopwatch = watchToggle;
            markLap = lap;
            using (var graphics = Graphics.FromHwnd(IntPtr.Zero))
                overlayScale = Math.Max(1, graphics.DpiX / 96f);
            Font = new Font("Segoe UI", 10);
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = !Program.Rendering;
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.None;
            ConfigureOverlay(timers, toggle, extend, open, opacityPercent);
            Shown += (o, e) => PublishOverlay();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            PublishOverlay();
        }

        void EnableDrag(Control target)
        {
            target.MouseDown += (sender, args) =>
            {
                if (args.Button != MouseButtons.Left)
                    return;
                dragging = true;
                dragOrigin = Cursor.Position;
                windowOrigin = Location;
                target.Capture = true;
            };
            target.MouseMove += (sender, args) =>
            {
                if (!dragging || !target.Capture)
                    return;
                var point = Cursor.Position;
                Location = new Point(windowOrigin.X + point.X - dragOrigin.X, windowOrigin.Y + point.Y - dragOrigin.Y);
            };
            target.MouseCaptureChanged += (sender, args) =>
            {
                if (!dragging || target.Capture)
                    return;
                dragging = false;
                if (Location != windowOrigin)
                {
                    ResizeToPreset(true);
                    RaiseLayoutChanged();
                }
            };
            target.MouseUp += (sender, args) => { if (args.Button == MouseButtons.Left) target.Capture = false; };
        }

        public void RefreshTimers(Dictionary<string, Countdown> active, DateTime now)
        {
            RefreshOverlay(active, now);
        }
    }
}
