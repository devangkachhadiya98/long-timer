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
        readonly Font labels = new Font("Segoe UI", 8);
        const TextFormatFlags textFlags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

        public TrackerChart()
        {
            DoubleBuffered = true;
            BackColor = UI.CardBg;
            SetStyle(ControlStyles.ResizeRedraw, true);
            AccessibleName = "Weekly record counts and current status counts";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                heading.Dispose();
                labels.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(UI.CardBg);
            if (Tracker == null || Width < 320 || Height < 85)
                return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int leftWidth = Width * 56 / 100;
            TextRenderer.DrawText(g, "Records by week", heading, new Point(0, 6), UI.Green, textFlags);
            TextRenderer.DrawText(g, "Current status", heading, new Point(leftWidth + 15, 6), UI.Green, textFlags);
            int top = TextRenderer.MeasureText("Ag", heading).Height + 14;
            var today = DateTime.Today;
            var weekly = TrackerStats.RecentWeeks(Tracker.Records, today, 8);
            double max = Math.Max(1, weekly.Max());
            float width = (leftWidth - 12) / 8f;
            int baseline = Height - 24;
            using (var brush = new SolidBrush(UI.StatusRunningFg))
            using (var quiet = new SolidBrush(UI.Line))
            using (var line = new Pen(UI.Line))
            {
                g.DrawLine(line, leftWidth, top, leftWidth, Height - 2);
                g.DrawLine(line, 0, baseline, leftWidth - 12, baseline);
                var first = TrackerStats.WeekStart(today).AddDays(-49);
                for (int i = 0; i < weekly.Length; i++)
                {
                    int height = (int)Math.Round((baseline - top - 20) * weekly[i] / max);
                    float x = i * width + width * .18f;
                    if (height > 0)
                        g.FillRectangle(brush, x, baseline - height, width * .64f, height);
                    string stamp = first.AddDays(i * 7).ToString("dd MMM");
                    if (i % 2 == 0 || i == 7)
                        TextRenderer.DrawText(g, stamp, labels, new Point((int)x, baseline + 5), UI.Muted, textFlags);
                    if (weekly[i] > 0)
                        TextRenderer.DrawText(g, weekly[i].ToString(), labels, new Point((int)x, baseline - height - 18), UI.Green, textFlags);
                }
                var groups = Tracker.Statuses.Select(stage => new KeyValuePair<string, int>(stage.Name, Tracker.Records.Count(item => item.StatusId == stage.Id))).ToList();
                if (groups.Count == 0)
                    return;
                int rowHeight = TextRenderer.MeasureText("Ag", labels).Height;
                int capacity = Math.Max(2, (Height - top - 2) / rowHeight);
                if (groups.Count > capacity)
                {
                    int remainder = groups.Skip(capacity - 1).Sum(group => group.Value);
                    groups = groups.Take(capacity - 1).ToList();
                    groups.Add(new KeyValuePair<string, int>("Other statuses", remainder));
                }
                int biggest = Math.Max(1, groups.Max(group => group.Value));
                int row = Math.Min(28, Math.Max(rowHeight, (Height - top - 2) / groups.Count));
                int labelWidth = Math.Min((Width - leftWidth) / 2, groups.Max(group => TextRenderer.MeasureText(group.Key, labels).Width) + 7);
                int xBar = leftWidth + 15 + labelWidth, barWidth = Math.Max(10, Width - xBar - 30);
                for (int i = 0; i < groups.Count; i++)
                {
                    int y = top + i * row;
                    TextRenderer.DrawText(g, groups[i].Key, labels, new Rectangle(leftWidth + 15, y, labelWidth - 3, row), UI.Green, textFlags | TextFormatFlags.EndEllipsis);
                    g.FillRectangle(quiet, xBar, y + 4, barWidth, Math.Max(3, row - 9));
                    if (groups[i].Value > 0)
                        g.FillRectangle(brush, xBar, y + 4, barWidth * groups[i].Value / biggest, Math.Max(3, row - 9));
                    TextRenderer.DrawText(g, groups[i].Value.ToString(), labels, new Point(xBar + barWidth + 6, y), UI.Muted, textFlags);
                }
            }
        }
    }
}
