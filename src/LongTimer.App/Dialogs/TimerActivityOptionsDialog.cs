using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LongTimer
{
    sealed class TimerActivityOptions : Form
    {
        readonly List<TimerActivity> items;
        readonly ListView list;
        readonly Label windowBanner, note;
        DateTime? timerFinishUtc;
        TimeSpan timerDuration;

        public IEnumerable<TimerActivity> Items
        {
            get
            {
                return items;
            }
        }

        public TimerActivityOptions(IEnumerable<TimerActivity> current, bool embedded = false)
        {
            items = current.Select(item => item.Copy()).ToList();
            Text = "Timer activities";
            Font = new Font("Segoe UI", 10);
            BackColor = UI.CardBg;
            UI.SetSurface(this, SurfaceRole.Card);
            ForeColor = UI.Green;
            ClientSize = new Size(585, 360);
            MinimumSize = embedded ? Size.Empty : new Size(500, 260);
            Padding = embedded ? new Padding(16, 12, 16, 8) : new Padding(20);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            HandleCreated += (o, e) => UI.MatchTitleBar(this);

            windowBanner = UI.Label("Activity alerts are delivered while this timer is running.", 9);
            windowBanner.Dock = DockStyle.Top;
            windowBanner.Margin = new Padding(0, 0, 0, 4);

            list = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                MultiSelect = false,
                HideSelection = false,
                AccessibleName = "Activities in this timer"
            };
            UI.StyleListView(list);
            list.Columns.Add("Activity", 170);
            list.Columns.Add("Start (local)", 135);
            list.Columns.Add("Finish (local)", 135);
            list.Columns.Add("Status", 95);
            list.SizeChanged += (o, e) =>
            {
                int width = Math.Max(160, list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
                list.Columns[0].Width = width * 29 / 100;
                list.Columns[1].Width = width * 26 / 100;
                list.Columns[2].Width = width * 26 / 100;
                list.Columns[3].Width = width - list.Columns[0].Width - list.Columns[1].Width - list.Columns[2].Width;
            };
            var add = UI.Button("Add activity", (o, e) => Edit(null));
            var edit = UI.Button("Edit", (o, e) => Edit(Selected()));
            var remove = UI.Button("Remove", (o, e) => { var item = Selected(); if (item != null) { items.Remove(item); RefreshItems(); } });
            var manage = UI.Row(add, edit, remove);
            manage.Dock = DockStyle.Top;
            list.SelectedIndexChanged += (o, e) => edit.Enabled = remove.Enabled = Selected() != null;
            list.DoubleClick += (o, e) => { var item = Selected(); if (item != null) Edit(item); };
            edit.Enabled = remove.Enabled = false;
            var save = UI.Primary("Save activities", (o, e) => DialogResult = DialogResult.OK);
            var cancel = UI.Button("Cancel", (o, e) => DialogResult = DialogResult.Cancel);
            var actions = UI.Row(save, cancel);
            actions.Dock = DockStyle.Bottom;
            note = UI.Label("Activity alerts are delivered while this timer is running.", 9);
            note.Dock = DockStyle.Bottom;
            Controls.Add(list);
            Controls.Add(manage);
            if (embedded)
                Controls.Add(windowBanner);
            Controls.Add(note);
            if (!embedded)
            {
                Controls.Add(actions);
                AcceptButton = save;
                CancelButton = cancel;
            }
            UI.ApplyControlTree(this);
            RefreshItems();
        }

        public void UpdateTimerWindow(DateTime? finishUtc, TimeSpan duration)
        {
            timerFinishUtc = finishUtc;
            timerDuration = duration;
            if (finishUtc.HasValue)
                windowBanner.Text = "Timer window: finishes " + finishUtc.Value.ToLocalTime().ToString("g") + " · Alerts fire while running.";
            else if (duration >= TimeSpan.FromSeconds(1))
                windowBanner.Text = "Timer duration: " + Countdown.Format(duration) + " · Alerts fire while this timer is running.";
            else
                windowBanner.Text = "Activity alerts are delivered while this timer is running.";
            RefreshItems();
        }

        TimerActivity Selected()
        {
            return list.SelectedItems.Count == 0 ? null : (TimerActivity)list.SelectedItems[0].Tag;
        }

        void RefreshItems()
        {
            list.Items.Clear();
            DateTime now = DateTime.UtcNow;
            bool hasOutside = false;
            foreach (var item in items.OrderBy(entry => entry.StartUtc))
            {
                string status;
                if (item.FinishUtc <= now)
                    status = "Finished";
                else if (timerFinishUtc.HasValue && item.StartUtc >= timerFinishUtc.Value)
                {
                    status = "Outside window";
                    hasOutside = true;
                }
                else if (item.StartUtc <= now)
                    status = "Active";
                else
                    status = "Upcoming";

                var row = new ListViewItem(item.Name) { Tag = item };
                row.SubItems.Add(item.StartUtc.ToLocalTime().ToString("g"));
                row.SubItems.Add(item.FinishUtc.ToLocalTime().ToString("g"));
                row.SubItems.Add(status);
                list.Items.Add(row);
            }

            if (hasOutside)
            {
                note.ForeColor = UI.Danger;
                UI.SetTone(note, LabelTone.Danger);
                note.Text = "Warning: activities starting after this timer finishes will not notify.";
            }
            else
            {
                note.ForeColor = UI.Muted;
                UI.SetTone(note, LabelTone.Muted);
                note.Text = "Activity alerts are delivered while this timer is running.";
            }
        }

        void Edit(TimerActivity item)
        {
            if (item == null && items.Count >= 64)
            {
                MessageBox.Show(this, "This timer already has 64 activities.");
                return;
            }
            using (var editor = new TimerActivityEditor(item, timerFinishUtc))
            {
                if (editor.ShowDialog(this) != DialogResult.OK)
                    return;
                if (item != null)
                    items.Remove(item);
                items.Add(editor.Result);
                RefreshItems();
            }
        }
    }

    sealed class TimerActivityEditor : Form
    {
        readonly TextBox name;
        readonly DateTimePicker startDate, startTime, finishDate, finishTime;
        readonly CheckBox onStart, onFinish;
        readonly Label error;
        public TimerActivity Result
        {
            get; private set;
        }

        public TimerActivityEditor(TimerActivity item, DateTime? timerFinishUtc = null)
        {
            Text = item == null ? "Add activity" : "Edit activity";
            Font = new Font("Segoe UI", 10);
            BackColor = UI.CardBg;
            UI.SetSurface(this, SurfaceRole.Card);
            ForeColor = UI.Green;
            ClientSize = new Size(435, 390);
            Padding = new Padding(20);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = MinimizeBox = MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            HandleCreated += (o, e) => UI.MatchTitleBar(this);
            var stack = UI.Stack();
            stack.BackColor = UI.CardBg;
            UI.SetSurface(stack, SurfaceRole.Card);

            DateTime start, finish;
            if (item != null)
            {
                start = item.StartUtc.ToLocalTime();
                finish = item.FinishUtc.ToLocalTime();
            }
            else
            {
                DateTime nowLocal = DateTime.Now;
                TimeSpan remaining = timerFinishUtc.HasValue ? timerFinishUtc.Value.ToLocalTime() - nowLocal : TimeSpan.Zero;
                if (remaining > TimeSpan.FromMinutes(2) && remaining < TimeSpan.FromMinutes(30))
                {
                    start = nowLocal.AddMinutes(Math.Max(1, Math.Round(remaining.TotalMinutes * 0.25)));
                    finish = nowLocal.AddMinutes(Math.Max((start - nowLocal).TotalMinutes + 1, Math.Round(remaining.TotalMinutes * 0.65)));
                }
                else
                {
                    start = nowLocal.AddMinutes(10);
                    finish = start.AddMinutes(15);
                }
            }

            name = new TextBox { Text = item == null ? "" : item.Name, MaxLength = 80 };
            startDate = DateInput(start);
            startTime = TimeInput(start);
            finishDate = DateInput(finish);
            finishTime = TimeInput(finish);
            stack.Controls.Add(UI.Field("Activity name", name, 320));
            stack.Controls.Add(UI.Row(UI.Field("Start date", startDate, 175), UI.Field("Start time (local)", startTime, 145)));
            stack.Controls.Add(UI.Row(UI.Field("Finish date", finishDate, 175), UI.Field("Finish time (local)", finishTime, 145)));
            onStart = new CheckBox { Text = "Notify at start", Checked = item == null || item.NotifyStart, AutoSize = true };
            onFinish = new CheckBox { Text = "Notify at finish", Checked = item == null || item.NotifyFinish, AutoSize = true };
            stack.Controls.Add(UI.Row(onStart, onFinish));
            error = UI.Label("", 9);
            error.ForeColor = UI.Danger;
            UI.SetTone(error, LabelTone.Danger);
            stack.Controls.Add(error);
            var save = UI.Primary("Save activity", (o, e) => Accept(item));
            var cancel = UI.Button("Cancel", (o, e) => DialogResult = DialogResult.Cancel);
            stack.Controls.Add(UI.Row(save, cancel));
            Controls.Add(stack);
            AcceptButton = save;
            CancelButton = cancel;
            UI.ApplyControlTree(this);
            VisibleChanged += (o, e) => UI.FitDialogToStack(this, stack);
            error.TextChanged += (o, e) => UI.FitDialogToStack(this, stack);
        }

        static DateTimePicker DateInput(DateTime value)
        {
            return new DateTimePicker { Format = DateTimePickerFormat.Short, Value = value };
        }
        static DateTimePicker TimeInput(DateTime value)
        {
            return new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Value = value };
        }

        static DateTime ReadUtc(DateTimePicker date, DateTimePicker time)
        {
            var local = DateTime.SpecifyKind(date.Value.Date.AddHours(time.Value.Hour).AddMinutes(time.Value.Minute), DateTimeKind.Unspecified);
            return TimeZoneInfo.ConvertTimeToUtc(local, TimeZoneInfo.Local);
        }

        void Accept(TimerActivity item)
        {
            DateTime start, finish;
            try
            {
                start = ReadUtc(startDate, startTime);
                finish = ReadUtc(finishDate, finishTime);
            }
            catch (ArgumentException) { error.Text = "Choose a valid local time."; return; }
            var entry = new TimerActivity
            {
                Name = name.Text.Trim(),
                StartUtc = start,
                FinishUtc = finish,
                NotifyStart = onStart.Checked,
                NotifyFinish = onFinish.Checked
            };
            if (!entry.IsValid())
            {
                error.Text = "Enter a name and a finish after the start.";
                return;
            }
            if (item != null)
            {
                entry.StartHandled = item.StartHandled && start == item.StartUtc;
                entry.FinishHandled = item.FinishHandled && finish == item.FinishUtc;
            }
            Result = entry;
            DialogResult = DialogResult.OK;
        }
    }
}
