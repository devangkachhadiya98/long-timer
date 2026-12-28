using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace LongTimer
{
    public sealed class IntervalColumn : Panel
    {
        readonly Label heading, value, precision;
        readonly Font displayFont;
        readonly bool primary;
        Font fittedFont;
        public int Mode
        {
            get; set;
        }

        public IntervalColumn(string caption, bool primary)
        {
            this.primary = primary;
            Dock = DockStyle.Fill;
            BackColor = Color.Transparent;
            Margin = new Padding(0);
            heading = Line(26, 10, UI.HeroCaption);
            heading.Text = caption;
            value = Line(58, 31, primary ? UI.BrightAccent : UI.HeroBrightText);
            value.Font = new Font("Segoe UI", 31, FontStyle.Bold);
            displayFont = value.Font;
            precision = Line(25, 10, UI.HeroCaption);
            Controls.Add(precision);
            Controls.Add(value);
            Controls.Add(heading);
            SizeChanged += (o, e) => FitValueWidth();
            value.TextChanged += (o, e) => FitValueWidth();
            Disposed += (o, e) => { if (fittedFont != null) fittedFont.Dispose(); displayFont.Dispose(); };
        }

        public void RefreshTheme()
        {
            heading.ForeColor = UI.HeroCaption;
            value.ForeColor = primary ? UI.BrightAccent : UI.HeroBrightText;
            precision.ForeColor = UI.HeroCaption;
            Invalidate(true);
        }

        static Label Line(int height, int points, Color color)
        {
            return new Label
            {
                Dock = DockStyle.Top,
                Height = height,
                BackColor = Color.Transparent,
                AutoEllipsis = true,
                ForeColor = color,
                Font = new Font("Segoe UI", points),
                UseMnemonic = false
            };
        }

        internal int ContentHeight
        {
            get
            {
                return heading.Height + value.Height + precision.Height;
            }
        }

        internal void FitText(int gap)
        {
            heading.Height = MainForm.TextHeight(heading, gap);
            value.Height = TextRenderer.MeasureText("Ag", displayFont).Height + Math.Max(gap, 6);
            precision.Height = MainForm.TextHeight(precision, 2);
        }

        public bool AccentValue
        {
            set
            {
                if (value)
                    this.value.ForeColor = UI.BrightAccent;
            }
        }

        void FitValueWidth()
        {
            if (ClientSize.Width < 40 || String.IsNullOrEmpty(value.Text))
                return;
            int required = TextRenderer.MeasureText(value.Text, displayFont).Width;
            float points = required <= ClientSize.Width ? displayFont.Size : Math.Max(12, displayFont.Size * (ClientSize.Width - 5) / required);
            if (Math.Abs(value.Font.Size - points) < 0.1f)
                return;
            var old = fittedFont;
            fittedFont = points >= displayFont.Size ? null : new Font(displayFont.FontFamily, points, displayFont.Style);
            value.Font = fittedFont ?? displayFont;
            if (old != null)
                old.Dispose();
        }

        public string Caption
        {
            set
            {
                heading.Text = value;
            }
        }

        public void Display(DateTime start, DateTime end)
        {
            TimeSpan span = end > start ? end - start : TimeSpan.Zero;
            string clock = String.Format("{0:00}:{1:00}:{2:00}", span.Hours, span.Minutes, span.Seconds);
            if (Mode == 1)
            {
                TimeSpan tail;
                string calendar = CalendarDifference(start.ToLocalTime(), end.ToLocalTime(), out tail);
                value.Text = calendar.Length > 0 ? calendar : clock;
                precision.Text = calendar.Length == 0 ? "hours : minutes : seconds" : CalendarClock(tail);
            }
            else if (Mode == 2 || Mode == 3)
            {
                value.Text = (Mode == 2 ? span.TotalDays : span.TotalHours).ToString("N2");
                precision.Text = Mode == 2 ? "Total days" : "Total hours";
            }
            else if (span.Days > 0)
            {
                value.Text = span.Days.ToString("N0") + (span.Days == 1 ? " day" : " days");
                precision.Text = ClockParts(span);
            }
            else
            {
                value.Text = clock;
                precision.Text = "hours : minutes : seconds";
            }
        }

        static string ClockParts(TimeSpan span)
        {
            return String.Format("{0} h   {1} min   {2} sec", span.Hours, span.Minutes, span.Seconds);
        }

        static string CalendarClock(TimeSpan span)
        {
            var parts = new List<string>(3);
            if (span.Hours > 0)
                parts.Add(span.Hours + " h");
            if (span.Minutes > 0)
                parts.Add(span.Minutes + " min");
            if (span.Seconds > 0)
                parts.Add(span.Seconds + " sec");
            return String.Join("   ", parts);
        }

        internal static string CalendarDifference(DateTime start, DateTime end, out TimeSpan tail)
        {
            if (end < start)
                end = start;
            int months = (end.Year - start.Year) * 12 + end.Month - start.Month;
            DateTime anniversary = start.AddMonths(months);
            if (anniversary > end && months > 0)
                anniversary = start.AddMonths(--months);
            tail = end - anniversary;
            var parts = new List<string>(3);
            if (months >= 12)
                parts.Add((months / 12).ToString("N0") + " yr");
            if (months % 12 > 0)
                parts.Add(months % 12 + " mo");
            if (tail.Days > 0)
                parts.Add(tail.Days.ToString("N0") + (parts.Count > 0 ? " d" : tail.Days == 1 ? " day" : " days"));
            tail = tail.Subtract(TimeSpan.FromDays(tail.Days));
            return String.Join("  ", parts);
        }
    }
}
