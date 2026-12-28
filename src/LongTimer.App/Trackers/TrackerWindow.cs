using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace LongTimer
{
    sealed class TrackerWindow : Form
    {
        readonly List<TrackerDefinition> trackers;
        readonly Action changed;
        readonly DataGridView grid;
        readonly Label totals;
        readonly TrackerChart chart;
        readonly ComboBox selector;
        readonly Button editTracker, addRecord, editRecord, deleteRecord;

        public TrackerWindow(List<TrackerDefinition> trackers, string preferredId, Action changed)
        {
            this.trackers = trackers;
            this.changed = changed;
            Text = "Trackers";
            Font = new Font("Segoe UI", 10);
            BackColor = UI.Paper;
            ForeColor = UI.Green;
            ClientSize = new Size(865, 615);
            MinimumSize = new Size(620, 465);
            Padding = new Padding(20);
            ShowInTaskbar = false;
            ShowIcon = false;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterParent;
            HandleCreated += (o, e) => UI.MatchTitleBar(this);
            Shown += (o, e) =>
            {
                if (Program.Rendering)
                    return;
                var area = Screen.FromControl(this).WorkingArea;
                Bounds = new Rectangle(Math.Max(area.Left, Left), Math.Max(area.Top, Top), Math.Min(Width, area.Width - 24), Math.Min(Height, area.Height - 24));
            };
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 229));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            selector = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 236, Margin = new Padding(0, 7, 12, 0), AccessibleName = "Tracker" };
            editTracker = UI.Button("Edit tracker", (o, e) => Design(Current()));
            var top = UI.Row(selector, UI.Primary("New tracker", (o, e) => Design(null)), editTracker);
            body.Controls.Add(top, 0, 0);

            var summary = UI.Card();
            summary.Dock = DockStyle.Fill;
            summary.Margin = Padding.Empty;
            totals = new Label { Dock = DockStyle.Top, Height = 34, Font = new Font("Segoe UI Semibold", 13), AutoEllipsis = true };
            chart = new TrackerChart { Dock = DockStyle.Fill };
            summary.Controls.Add(chart);
            summary.Controls.Add(totals);
            body.Controls.Add(summary, 0, 1);
            grid = UI.Grid();
            grid.CellDoubleClick += (o, e) => { if (e.RowIndex >= 0) EditRecord((TrackerRecord)grid.Rows[e.RowIndex].Tag); };
            addRecord = UI.Primary("Add record", (o, e) => EditRecord(null));
            editRecord = UI.Button("Edit record", (o, e) => { var record = Selected(); if (record != null) EditRecord(record); });
            deleteRecord = UI.Button("Delete record", (o, e) =>
            {
                var tracker = Current();
                var record = Selected();
                if (tracker == null || record == null || MessageBox.Show(this, "Delete this record and its updates?", "Delete record", MessageBoxButtons.YesNo) != DialogResult.Yes)
                    return;
                tracker.Records.Remove(record);
                changed();
                RefreshRecords();
            });
            grid.SelectionChanged += (o, e) => editRecord.Enabled = deleteRecord.Enabled = Selected() != null;
            var actions = UI.Row(addRecord, editRecord, deleteRecord);
            actions.Padding = new Padding(0, 8, 0, 0);
            body.Controls.Add(actions, 0, 2);
            body.Controls.Add(grid, 0, 3);
            Controls.Add(body);
            UI.ApplyControlTree(this);
            VisibleChanged += (o, e) =>
            {
                if (!Visible)
                    return;
                body.RowStyles[0].Height = top.PreferredSize.Height + 6;
                body.RowStyles[2].Height = actions.PreferredSize.Height + 8;
            };
            selector.SelectedIndexChanged += (o, e) => RefreshRecords();
            RefreshTrackers(preferredId);
        }

        TrackerDefinition Current()
        {
            return selector.SelectedItem as TrackerDefinition;
        }
        TrackerRecord Selected()
        {
            return grid.SelectedRows.Count == 0 ? null : grid.SelectedRows[0].Tag as TrackerRecord;
        }

        void RefreshTrackers(string preferred)
        {
            selector.Items.Clear();
            selector.Items.AddRange(trackers.Cast<object>().ToArray());
            selector.SelectedIndex = trackers.Count == 0 ? -1 : Math.Max(0, trackers.FindIndex(item => item.Id == preferred));
            RefreshRecords();
        }

        void Design(TrackerDefinition tracker)
        {
            using (var dialog = new TrackerDesignDialog(tracker))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                if (dialog.DeleteRequested)
                {
                    trackers.Remove(tracker);
                    changed();
                    RefreshTrackers(null);
                    return;
                }
                if (tracker == null)
                    trackers.Add(dialog.Result);
                else
                    trackers[trackers.IndexOf(tracker)] = dialog.Result;
                changed();
                RefreshTrackers(dialog.Result.Id);
            }
        }

        void EditRecord(TrackerRecord record)
        {
            var tracker = Current();
            if (tracker == null)
                return;
            using (var dialog = new TrackerRecordEditor(tracker, record))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                if (record == null)
                    tracker.Records.Add(dialog.Result);
                else
                    tracker.Records[tracker.Records.IndexOf(record)] = dialog.Result;
                changed();
                RefreshRecords(dialog.Result.Id);
            }
        }

        void RefreshRecords(string selected = null)
        {
            var tracker = Current();
            editTracker.Enabled = addRecord.Enabled = tracker != null;
            grid.Rows.Clear();
            grid.Columns.Clear();
            if (tracker != null)
            {
                var visible = tracker.Fields.Where(field => field.Visible).ToList();
                grid.Columns.Add("Title", tracker.TitleLabel);
                grid.Columns.Add("Date", tracker.DateLabel);
                grid.Columns.Add("Status", "Status");
                foreach (var field in visible)
                    grid.Columns.Add("Field_" + field.Id, field.Name);
                foreach (DataGridViewColumn column in grid.Columns)
                    column.MinimumWidth = 92;
                foreach (var entry in tracker.Records.OrderByDescending(item => item.Date).ThenBy(item => item.Title))
                {
                    var values = new List<object> { entry.Title, entry.Date.ToString("d"), tracker.StatusName(entry.StatusId) };
                    foreach (var field in visible)
                        values.Add(DisplayValue(field, entry.ValueFor(field.Id)));
                    int row = grid.Rows.Add(values.ToArray());
                    grid.Rows[row].Tag = entry;
                    if (entry.Id == selected)
                        grid.CurrentCell = grid.Rows[row].Cells[0];
                }
            }
            totals.Text = tracker == null ? "Create a tracker to get started" :
             tracker.Records.Count + " records   ·   " + tracker.OpenCount() + " open   ·   " + (tracker.Records.Count - tracker.OpenCount()) + " complete";
            chart.Tracker = tracker;
            chart.AccessibleDescription = totals.Text;
            chart.Invalidate();
            editRecord.Enabled = deleteRecord.Enabled = Selected() != null;
        }

        static string DisplayValue(TrackerField field, string value)
        {
            if (field.Type == TrackerFieldType.Checkbox)
                return value.Length == 0 ? "" : value == "true" ? "Yes" : "No";
            DateTime date;
            if (field.Type == TrackerFieldType.Date && DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                return date.ToString("d");
            decimal number;
            if (field.Type == TrackerFieldType.Number && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out number))
                return number.ToString(CultureInfo.CurrentCulture);
            return value;
        }
    }

    sealed class TrackerChart : Control
    {
        public TrackerDefinition Tracker;
        readonly Font heading = new Font("Segoe UI Semibold", 10);
        readonly Font labels = new Font("Segoe UI", 8.25f);
        readonly Font valuesFont = new Font("Segoe UI Semibold", 8.25f);
        readonly ToolTip tip = new ToolTip { InitialDelay = 120, ReshowDelay = 80, AutoPopDelay = 4000 };
        RectangleF[] weekHitRects = Array.Empty<RectangleF>();
        string[] weekTooltips = Array.Empty<string>();
        int hoveredWeek = -1;
        const TextFormatFlags textFlags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

        public TrackerChart()
        {
            DoubleBuffered = true;
            BackColor = UI.CardBg;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            AccessibleName = "Weekly record counts and current status counts";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                heading.Dispose();
                labels.Dispose();
                valuesFont.Dispose();
                tip.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int next = -1;
            for (int i = 0; i < weekHitRects.Length; i++)
            {
                if (weekHitRects[i].Contains(e.Location))
                {
                    next = i;
                    break;
                }
            }
            if (next != hoveredWeek)
            {
                hoveredWeek = next;
                tip.SetToolTip(this, next >= 0 && next < weekTooltips.Length ? weekTooltips[next] : "");
                Cursor = next >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoveredWeek != -1)
            {
                hoveredWeek = -1;
                tip.SetToolTip(this, "");
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        static GraphicsPath RoundedTopBar(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            float r = Math.Max(0.5f, Math.Min(radius, Math.Min(rect.Width / 2f, rect.Height)));
            float d = r * 2f;
            path.AddLine(rect.Left, rect.Bottom, rect.Left, rect.Top + r);
            path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
            path.AddLine(rect.Right, rect.Top + r, rect.Right, rect.Bottom);
            path.CloseFigure();
            return path;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(UI.CardBg);
            if (Tracker == null || Width < 320 || Height < 85)
            {
                weekHitRects = Array.Empty<RectangleF>();
                weekTooltips = Array.Empty<string>();
                return;
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int leftWidth = Width * 55 / 100;
            int chartRight = leftWidth - 16;
            TextRenderer.DrawText(g, "Records by week", heading, new Point(0, 4), UI.Green, textFlags);
            TextRenderer.DrawText(g, "Current status", heading, new Point(leftWidth + 16, 4), UI.Green, textFlags);

            int top = TextRenderer.MeasureText("Ag", heading).Height + 16;
            var today = DateTime.Today;
            var weekly = TrackerStats.RecentWeeks(Tracker.Records, today, 8);
            double max = Math.Max(1, weekly.Max());
            float slotWidth = Math.Max(16f, chartRight / 8f);
            int baseline = Height - 24;
            int plotTop = top + 14;
            int plotHeight = Math.Max(16, baseline - plotTop);

            var hitRects = new RectangleF[weekly.Length];
            var tips = new string[weekly.Length];

            using (var line = new Pen(UI.Line, 1f))
            using (var guide = new Pen(Color.FromArgb(UI.IsDark ? 80 : 120, UI.Line), 1f) { DashPattern = new[] { 4f, 4f } })
            using (var stubBrush = new SolidBrush(Color.FromArgb(UI.IsDark ? 95 : 150, UI.Line)))
            {
                // Subtle vertical divider between chart panels
                g.DrawLine(line, leftWidth, top - 4, leftWidth, Height - 4);
                // Horizontal dashed guide lines (top & middle) + solid baseline
                g.DrawLine(guide, 0, plotTop, chartRight, plotTop);
                g.DrawLine(guide, 0, plotTop + plotHeight / 2f, chartRight, plotTop + plotHeight / 2f);
                g.DrawLine(line, 0, baseline, chartRight, baseline);

                var first = TrackerStats.WeekStart(today).AddDays(-49);
                for (int i = 0; i < weekly.Length; i++)
                {
                    var weekDate = first.AddDays(i * 7);
                    string stamp = weekDate.ToString("dd MMM");
                    tips[i] = "Week of " + stamp + ": " + weekly[i] + (weekly[i] == 1 ? " record" : " records");

                    float slotLeft = i * slotWidth;
                    float barW = Math.Min(30f, slotWidth * 0.58f);
                    float x = slotLeft + (slotWidth - barW) / 2f;
                    hitRects[i] = new RectangleF(slotLeft, plotTop - 16, slotWidth, baseline - (plotTop - 16) + 22);

                    bool dimmed = hoveredWeek >= 0 && hoveredWeek != i;
                    int topAlpha = dimmed ? 115 : 255;
                    int botAlpha = dimmed ? 75 : 145;

                    float barH = (float)Math.Round(plotHeight * weekly[i] / max);
                    if (weekly[i] > 0 && barH >= 4f)
                    {
                        var barRect = new RectangleF(x, baseline - barH, barW, barH);
                        float radius = Math.Min(6f, Math.Min(barW / 3f, barH / 2f));
                        using (var path = RoundedTopBar(barRect, radius))
                        using (var grad = new LinearGradientBrush(
                            new RectangleF(barRect.X, barRect.Y - 1f, barRect.Width, barRect.Height + 2f),
                            Color.FromArgb(topAlpha, UI.StatusRunningFg),
                            Color.FromArgb(botAlpha, UI.StatusRunningFg),
                            LinearGradientMode.Vertical))
                        {
                            g.FillPath(grad, path);
                        }
                        string valText = weekly[i].ToString();
                        Size valSize = TextRenderer.MeasureText(valText, valuesFont, Size.Empty, textFlags);
                        int valX = (int)Math.Round(x + (barW - valSize.Width) / 2f);
                        TextRenderer.DrawText(g, valText, valuesFont, new Point(valX, (int)(baseline - barH - valSize.Height - 3)), dimmed ? UI.Muted : UI.Green, textFlags);
                    }
                    else
                    {
                        using (var stub = UI.Round(new RectangleF(x, baseline - 3f, barW, 3f), 1.5f))
                            g.FillPath(stubBrush, stub);
                    }

                    if (i % 2 == 0 || i == 7)
                    {
                        Size lblSize = TextRenderer.MeasureText(stamp, labels, Size.Empty, textFlags);
                        int lblX = (int)Math.Max(0, Math.Min(chartRight - lblSize.Width, Math.Round(x + (barW - lblSize.Width) / 2f)));
                        TextRenderer.DrawText(g, stamp, labels, new Point(lblX, baseline + 6), hoveredWeek == i ? UI.Green : UI.Muted, textFlags);
                    }
                }

                weekHitRects = hitRects;
                weekTooltips = tips;

                var groups = Tracker.Statuses.Select(stage => new KeyValuePair<string, int>(stage.Name, Tracker.Records.Count(item => item.StatusId == stage.Id))).ToList();
                if (groups.Count == 0)
                    return;
                int total = Math.Max(1, groups.Sum(group => group.Value));
                int rowHeight = TextRenderer.MeasureText("Ag", labels).Height;
                int capacity = Math.Max(2, (Height - top - 6) / (rowHeight + 12));
                if (groups.Count > capacity)
                {
                    int remainder = groups.Skip(capacity - 1).Sum(group => group.Value);
                    groups = groups.Take(capacity - 1).ToList();
                    groups.Add(new KeyValuePair<string, int>("Other statuses", remainder));
                }

                int rowPitch = Math.Min(38, Math.Max(rowHeight + 12, (Height - top - 8) / groups.Count));
                int panelLeft = leftWidth + 16;
                int panelWidth = Math.Max(60, Width - panelLeft - 4);
                int barHStatus = 9;
                int trackRadius = barHStatus / 2;

                using (var trackBrush = new SolidBrush(UI.Line))
                {
                    for (int i = 0; i < groups.Count; i++)
                    {
                        int y = top + i * rowPitch;
                        int pct = (int)Math.Round(100.0 * groups[i].Value / total);
                        string metric = groups[i].Value + " · " + pct + "%";
                        Size metricSize = TextRenderer.MeasureText(metric, valuesFont, Size.Empty, textFlags);

                        TextRenderer.DrawText(g, groups[i].Key, labels, new Rectangle(panelLeft, y, Math.Max(20, panelWidth - metricSize.Width - 10), rowHeight), UI.Green, textFlags | TextFormatFlags.EndEllipsis);
                        TextRenderer.DrawText(g, metric, valuesFont, new Point(panelLeft + panelWidth - metricSize.Width, y), UI.Muted, textFlags);

                        int barY = y + rowHeight + 4;
                        if (barY + barHStatus <= Height - 2)
                        {
                            using (var track = UI.Round(new RectangleF(panelLeft, barY, panelWidth, barHStatus), trackRadius))
                                g.FillPath(trackBrush, track);

                            if (groups[i].Value > 0)
                            {
                                float fillW = Math.Max(barHStatus, panelWidth * groups[i].Value / (float)total);
                                int shadeAlpha = i == groups.Count - 1 ? 255 : Math.Max(155, 215 - (groups.Count - 1 - i) * 30);
                                using (var fillBrush = new SolidBrush(Color.FromArgb(shadeAlpha, UI.StatusRunningFg)))
                                using (var fill = UI.Round(new RectangleF(panelLeft, barY, fillW, barHStatus), trackRadius))
                                    g.FillPath(fillBrush, fill);
                            }
                        }
                    }
                }
            }
        }
    }
}
