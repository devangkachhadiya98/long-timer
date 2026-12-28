using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LongTimer
{
    internal sealed class StatusOptions : Form
    {
        readonly List<StatusSchedule> schedules;
        readonly ListBox entries;
        readonly Label summaryLabel;
        readonly CheckBox wake, startup, chime, whilePaused;

        public event EventHandler OptionsChanged;

        public StatusOptions(Countdown timer, bool embedded = false)
        {
            schedules = timer.StatusSchedules.Select(s => s.Copy()).ToList();
            Text = "Timer status notifications";
            Font = new Font("Segoe UI", 10);
            ForeColor = UI.Green;
            BackColor = UI.CardBg;
            UI.SetSurface(this, SurfaceRole.Card);
            ClientSize = new Size(560, 445);
            MinimumSize = embedded ? Size.Empty : new Size(510, 446);
            Padding = embedded ? new Padding(16, 12, 16, 8) : new Padding(19);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterParent;
            TopMost = !embedded;
            HandleCreated += (o, e) => UI.MatchTitleBar(this);

            var heading = UI.Label(timer.Name, 17);
            heading.Dock = DockStyle.Top;
            heading.AutoSize = false;
            heading.Height = 45;

            var scheduleIntro = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = UI.CardBg };
            UI.SetSurface(scheduleIntro, SurfaceRole.Card);
            var introTitle = UI.Label("Scheduled progress check-ins", 13);
            introTitle.Location = new Point(0, 0);
            var introSubtitle = UI.Label("Send periodic notifications showing remaining time on this timer.", 9);
            introSubtitle.Location = new Point(0, 28);
            scheduleIntro.Controls.Add(introTitle);
            scheduleIntro.Controls.Add(introSubtitle);

            entries = new ListBox { Dock = DockStyle.Fill, AccessibleName = "Status schedules" };
            var edit = UI.Button("Edit", (o, e) => EditSchedule(entries.SelectedIndex));
            var remove = UI.Button("Remove", (o, e) =>
            {
                if (entries.SelectedIndex < 0)
                    return;
                schedules.RemoveAt(entries.SelectedIndex);
                RefreshEntries();
                RaiseChanged();
            });
            var scheduleRow = UI.Row(UI.Button("Add schedule", (o, e) => EditSchedule(-1)), edit, remove);
            scheduleRow.Dock = DockStyle.Bottom;
            scheduleRow.Padding = new Padding(0, 7, 0, 0);
            edit.Enabled = remove.Enabled = false;
            entries.SelectedIndexChanged += (o, e) => edit.Enabled = remove.Enabled = entries.SelectedIndex >= 0;
            entries.DoubleClick += (o, e) => { if (entries.SelectedIndex >= 0) EditSchedule(entries.SelectedIndex); };

            summaryLabel = UI.Label("", 9);
            summaryLabel.Dock = DockStyle.Bottom;
            summaryLabel.AutoSize = false;
            summaryLabel.Height = 22;

            var triggersHeading = UI.Label("Automatic triggers & delivery options", 12);
            triggersHeading.Margin = new Padding(0, 6, 0, 2);
            wake = Choice("When Windows wakes from sleep or hibernation", timer.StatusOnWake);
            startup = Choice("When Long Timer starts with Windows", timer.StatusOnStartup);
            chime = Choice("Play the status update sound", timer.StatusChime);
            whilePaused = Choice("Send status updates while paused", timer.StatusWhilePaused);
            wake.CheckedChanged += (o, e) => { UpdateDependentOptions(); RaiseChanged(); };
            startup.CheckedChanged += (o, e) => { UpdateDependentOptions(); RaiseChanged(); };
            chime.CheckedChanged += (o, e) => RaiseChanged();
            whilePaused.CheckedChanged += (o, e) => RaiseChanged();

            var choices = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 165, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            choices.Controls.AddRange(new Control[] { triggersHeading, wake, startup, chime, whilePaused });
            VisibleChanged += (o, e) =>
            {
                if (Visible)
                    choices.Height = choices.Controls.Cast<Control>().Sum(choice => choice.PreferredSize.Height + choice.Margin.Vertical) + 4;
            };

            Controls.Add(entries);
            Controls.Add(scheduleIntro);
            if (!embedded)
                Controls.Add(heading);
            Controls.Add(scheduleRow);
            Controls.Add(summaryLabel);
            Controls.Add(choices);
            if (!embedded)
            {
                var save = UI.Primary("Save notifications", (o, e) => { ApplyTo(timer); DialogResult = DialogResult.OK; });
                var cancel = UI.Button("Cancel", (o, e) => DialogResult = DialogResult.Cancel);
                var buttons = UI.Row(save, cancel);
                buttons.Dock = DockStyle.Bottom;
                Controls.Add(buttons);
                AcceptButton = save;
                CancelButton = cancel;
            }
            UI.ApplyControlTree(this);
            RefreshEntries();
        }

        internal void ApplyTo(Countdown timer)
        {
            foreach (var schedule in schedules)
            {
                var live = timer.StatusSchedules.Find(existing => existing.Cadence == schedule.Cadence &&
                 existing.IntervalDays == schedule.IntervalDays && existing.Weekday == schedule.Weekday && existing.MonthDay == schedule.MonthDay &&
                 existing.MinuteOfDay == schedule.MinuteOfDay && existing.AnchorDate == schedule.AnchorDate);
                if (live != null && live.LastDeliveredUtc > schedule.LastDeliveredUtc)
                    schedule.LastDeliveredUtc = live.LastDeliveredUtc;
            }
            timer.StatusSchedules = schedules;
            timer.StatusOnWake = wake.Checked;
            timer.StatusOnStartup = startup.Checked;
            timer.StatusChime = chime.Checked;
            timer.StatusWhilePaused = whilePaused.Checked;
        }

        void UpdateDependentOptions()
        {
            bool anyTrigger = schedules.Count > 0 || wake.Checked || startup.Checked;
            chime.Enabled = anyTrigger;
            whilePaused.Enabled = anyTrigger;
            summaryLabel.Text = schedules.Count == 0
                ? "No scheduled check-ins yet. Add a schedule or enable wake/startup triggers below."
                : schedules.Count + (schedules.Count == 1 ? " scheduled check-in configured." : " scheduled check-ins configured.");
        }

        void RaiseChanged()
        {
            if (OptionsChanged != null)
                OptionsChanged(this, EventArgs.Empty);
        }

        void RefreshEntries()
        {
            entries.Items.Clear();
            foreach (var schedule in schedules)
            {
                DateTime next = schedule.NextAfter(DateTime.UtcNow, TimeZoneInfo.Local);
                entries.Items.Add(schedule.Description + "  ·  Next " + next.ToLocalTime().ToString("ddd, dd MMM"));
            }
            UpdateDependentOptions();
        }

        void EditSchedule(int index)
        {
            if (index < 0 && schedules.Count >= 64)
            {
                MessageBox.Show(this, "A timer supports up to 64 scheduled times.");
                return;
            }
            using (var dialog = new ScheduleEditor(index < 0 ? new StatusSchedule() : schedules[index]))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;
                if (index < 0)
                {
                    index = schedules.Count;
                    schedules.Add(dialog.Result);
                }
                else
                    schedules[index] = dialog.Result;
                RefreshEntries();
                entries.SelectedIndex = index;
                RaiseChanged();
            }
        }

        static CheckBox Choice(string text, bool selected)
        {
            return new CheckBox { Text = text, Checked = selected, AutoSize = true, Margin = new Padding(0, 5, 0, 5) };
        }
    }

    internal sealed class ScheduleEditor : Form
    {
        public StatusSchedule Result
        {
            get; private set;
        }

        public ScheduleEditor(StatusSchedule current)
        {
            Text = "Status notification time";
            Font = new Font("Segoe UI", 10);
            BackColor = UI.CardBg;
            UI.SetSurface(this, SurfaceRole.Card);
            ForeColor = UI.Green;
            ClientSize = new Size(360, 365);
            Padding = new Padding(18);
            AutoScaleMode = AutoScaleMode.Dpi;
            HandleCreated += (o, e) => UI.MatchTitleBar(this);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            var stack = UI.Stack();
            stack.BackColor = UI.CardBg;
            UI.SetSurface(stack, SurfaceRole.Card);
            var repeat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            repeat.Items.AddRange(new[] { "Every N days", "Weekly", "Monthly" });
            repeat.SelectedIndex = (int)current.Cadence;
            var interval = UI.Number(365, current.IntervalDays, 95);
            interval.Minimum = 1;
            var day = UI.Number(31, current.MonthDay, 95);
            day.Minimum = 1;
            var weekday = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            weekday.Items.AddRange(Enum.GetNames(typeof(DayOfWeek)));
            weekday.SelectedIndex = current.Weekday;
            var anchor = new DateTimePicker { Format = DateTimePickerFormat.Short };
            anchor.MinDate = new DateTime(1900, 1, 1);
            anchor.MaxDate = new DateTime(9998, 12, 31);
            anchor.Value = current.AnchorDate;
            var time = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true, Value = DateTime.Today.AddMinutes(current.MinuteOfDay) };
            stack.Controls.Add(UI.Field("Repeat", repeat, 270));
            var intervalFields = UI.Row(UI.Field("Days between alerts", interval, 126), UI.Field("Starting date", anchor, 138));
            var weeklyFields = UI.Field("Day of week", weekday, 270);
            var monthlyFields = UI.Field("Day of month", day, 270);
            stack.Controls.AddRange(new[] { intervalFields, weeklyFields, monthlyFields, UI.Field("Local time", time, 110) });
            var note = UI.Label("Short months use the last day.", 9);
            stack.Controls.Add(note);
            Action update = () =>
            {
                intervalFields.Visible = repeat.SelectedIndex == 0;
                weeklyFields.Visible = repeat.SelectedIndex == 1;
                monthlyFields.Visible = note.Visible = repeat.SelectedIndex == 2;
            };
            repeat.SelectedIndexChanged += (o, e) => update();
            update();
            var save = UI.Primary("Save time", (o, e) =>
            {
                Result = new StatusSchedule
                {
                    Cadence = (StatusCadence)repeat.SelectedIndex,
                    IntervalDays = (int)interval.Value,
                    Weekday = weekday.SelectedIndex,
                    MonthDay = (int)day.Value,
                    AnchorDate = anchor.Value.Date,
                    MinuteOfDay = time.Value.Hour * 60 + time.Value.Minute,
                    LastDeliveredUtc = DateTime.UtcNow
                };
                DialogResult = DialogResult.OK;
            });
            var cancel = UI.Button("Cancel", (o, e) => DialogResult = DialogResult.Cancel);
            AcceptButton = save;
            CancelButton = cancel;
            stack.Controls.Add(UI.Row(save, cancel));
            Controls.Add(stack);
            UI.ApplyControlTree(this);
        }
    }
}
