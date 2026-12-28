using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LongTimer
{
    sealed class BreakReminderOptions : Form
    {
        readonly SortedSet<int> offsets;
        readonly ListBox entries;
        readonly Label feedback;
        readonly NumericUpDown hours, minutes;
        readonly bool embedded;
        TimeSpan timerDuration;

        public event EventHandler OffsetsChanged;

        public IEnumerable<int> Offsets
        {
            get
            {
                return offsets;
            }
        }

        public BreakReminderOptions(IEnumerable<int> current, bool embedded = false)
        {
            this.embedded = embedded;
            offsets = new SortedSet<int>(current);
            Text = "Break reminders";
            Font = new Font("Segoe UI", 10);
            BackColor = UI.CardBg;
            UI.SetSurface(this, SurfaceRole.Card);
            ForeColor = UI.Green;
            ClientSize = embedded ? new Size(560, 215) : new Size(420, 375);
            Padding = embedded ? Padding.Empty : new Padding(20);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = embedded ? FormBorderStyle.None : FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            HandleCreated += (o, e) => UI.MatchTitleBar(this);

            var stack = UI.Stack();
            stack.BackColor = UI.CardBg;
            UI.SetSurface(stack, SurfaceRole.Card);
            stack.AutoScroll = !embedded;
            if (!embedded)
                stack.Controls.Add(UI.Label("Time from the start of each run", 11));

            entries = new ListBox
            {
                Width = embedded ? 380 : 322,
                Height = embedded ? 86 : 112,
                AccessibleName = "Scheduled break reminders"
            };
            stack.Controls.Add(entries);

            hours = UI.Number(BreakReminder.MaximumMinutes / 60, 0, 105);
            minutes = UI.Number(59, 25, 82);
            var add = UI.Button("Add break", (o, e) => AddBreak());
            add.Margin = new Padding(0, 26, 8, 0);
            var remove = UI.Button("Remove selected", (o, e) =>
            {
                if (entries.SelectedIndex < 0)
                    return;
                offsets.Remove(offsets.ElementAt(entries.SelectedIndex));
                RefreshEntries();
                RaiseChanged();
            });
            remove.Margin = new Padding(0, 26, 0, 0);

            var hourField = UI.Field("Hours", hours, 105);
            var minuteField = UI.Field("Minutes", minutes, 82);
            hours.AccessibleName = "Break hours";
            minutes.AccessibleName = "Break minutes";

            if (embedded)
            {
                stack.Controls.Add(UI.Row(hourField, minuteField, add, remove));
            }
            else
            {
                stack.Controls.Add(UI.Row(hourField, minuteField, add));
                stack.Controls.Add(remove);
            }

            entries.SelectedIndexChanged += (o, e) => remove.Enabled = entries.SelectedIndex >= 0;
            feedback = UI.Label("Break reminders leave the countdown running.", 9);
            stack.Controls.Add(feedback);

            var save = UI.Primary("Save breaks", (o, e) => DialogResult = DialogResult.OK);
            var cancel = UI.Button("Cancel", (o, e) => DialogResult = DialogResult.Cancel);
            if (!embedded)
            {
                stack.Controls.Add(UI.Row(save, cancel));
                AcceptButton = save;
                CancelButton = cancel;
                VisibleChanged += (o, e) => UI.FitDialogToStack(this, stack);
            }
            Controls.Add(stack);
            remove.Enabled = false;
            UI.ApplyControlTree(this);
            RefreshEntries();
        }

        public void UpdateTimerDuration(TimeSpan effectiveDuration)
        {
            timerDuration = effectiveDuration;
            UpdateFeedbackText();
        }

        void AddBreak()
        {
            int offset = (int)hours.Value * 60 + (int)minutes.Value;
            if (offset < 1 || offset > BreakReminder.MaximumMinutes)
            {
                feedback.ForeColor = UI.Danger;
                UI.SetTone(feedback, LabelTone.Danger);
                feedback.Text = "Enter a break time of at least 1 minute.";
                return;
            }
            if (offsets.Contains(offset))
            {
                feedback.ForeColor = UI.Danger;
                UI.SetTone(feedback, LabelTone.Danger);
                feedback.Text = "A break is already scheduled at that time.";
                return;
            }
            if (offsets.Count >= 64)
            {
                feedback.ForeColor = UI.Danger;
                UI.SetTone(feedback, LabelTone.Danger);
                feedback.Text = "This timer already has 64 break reminders.";
                return;
            }
            offsets.Add(offset);
            RefreshEntries();
            entries.SelectedIndex = offsets.ToList().IndexOf(offset);
            RaiseChanged();
        }

        void RaiseChanged()
        {
            if (OffsetsChanged != null)
                OffsetsChanged(this, EventArgs.Empty);
        }

        void UpdateFeedbackText()
        {
            if (timerDuration >= TimeSpan.FromMinutes(1) && offsets.Any(offset => offset >= timerDuration.TotalMinutes))
            {
                feedback.ForeColor = UI.Danger;
                UI.SetTone(feedback, LabelTone.Danger);
                feedback.Text = "Note: breaks at or past the timer duration will not fire unless extended.";
            }
            else
            {
                feedback.ForeColor = UI.Muted;
                UI.SetTone(feedback, LabelTone.Muted);
                feedback.Text = embedded
                    ? "Time from the start of each run; leaves the countdown running."
                    : "Break reminders leave the countdown running.";
            }
        }

        void RefreshEntries()
        {
            entries.Items.Clear();
            foreach (int offset in offsets)
                entries.Items.Add(BreakReminder.OffsetText(offset) + " after start");
            UpdateFeedbackText();
        }
    }
}
