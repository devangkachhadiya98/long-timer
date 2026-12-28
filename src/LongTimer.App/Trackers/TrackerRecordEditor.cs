using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace LongTimer
{
    sealed class TrackerRecordEditor : Form
    {
        readonly TrackerDefinition tracker;
        readonly TrackerRecord original;
        readonly Dictionary<TrackerField, Control> inputs = new Dictionary<TrackerField, Control>();
        readonly TextBox title, notes;
        readonly DateTimePicker date;
        readonly ComboBox status;
        public TrackerRecord Result
        {
            get; private set;
        }

        public TrackerRecordEditor(TrackerDefinition tracker, TrackerRecord record)
        {
            this.tracker = tracker;
            original = record;
            Text = record == null ? "Add record" : "Edit record";
            Font = new Font("Segoe UI", 10);
            BackColor = UI.CardBg;
            UI.SetSurface(this, SurfaceRole.Card);
            ForeColor = UI.Green;
            ClientSize = new Size(445, 520);
            Padding = new Padding(18);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = false;
            HandleCreated += (o, e) => UI.MatchTitleBar(this);
            var stack = UI.Stack();
            title = new TextBox { Text = record == null ? "" : record.Title, MaxLength = 160 };
            var initialDate = record == null ? DateTime.Today : record.Date.Date;
            if (initialDate < DateTimePicker.MinimumDateTime || initialDate > DateTimePicker.MaximumDateTime)
                initialDate = DateTime.Today;
            date = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = initialDate };
            status = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            status.Items.AddRange(tracker.Statuses.Cast<object>().ToArray());
            status.SelectedIndex = record == null ? 0 : Math.Max(0, tracker.Statuses.FindIndex(item => item.Id == record.StatusId));
            notes = new TextBox { Text = record == null ? "" : record.Notes, Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 4000, Height = 65 };
            stack.Controls.Add(UI.Field(tracker.TitleLabel, title, 340));
            stack.Controls.Add(UI.Field(tracker.DateLabel, date, 340));
            stack.Controls.Add(UI.Field("Status", status, 340));
            foreach (var field in tracker.Fields.Where(item => item.Visible))
            {
                var input = FieldInput(field, record == null ? "" : record.ValueFor(field.Id));
                inputs.Add(field, input);
                stack.Controls.Add(UI.Field(field.Name, input, 340));
            }
            var noteField = UI.Field("Notes", notes, 340);
            noteField.Height = 102;
            stack.Controls.Add(noteField);
            if (record != null && record.History.Count > 0)
            {
                stack.Controls.Add(UI.Label("Update history", 11));
                var history = new ListBox { Width = 340, Height = 90, HorizontalScrollbar = true, AccessibleName = "Update history" };
                foreach (var update in record.History.AsEnumerable().Reverse())
                {
                    string note = (update.Notes ?? "").Replace("\r", " ").Replace("\n", " ");
                    history.Items.Add(update.TimeUtc.ToLocalTime().ToString("g") + " · " + update.Status + (note.Length == 0 ? "" : " · " + note));
                }
                stack.Controls.Add(history);
            }
            var save = UI.Primary("Save record", (o, e) => Commit());
            var cancel = UI.Button("Cancel", (o, e) => DialogResult = DialogResult.Cancel);
            var bar = UI.Row(save, cancel);
            bar.Dock = DockStyle.Bottom;
            bar.Padding = new Padding(0, 10, 0, 0);
            Controls.Add(stack);
            Controls.Add(bar);
            AcceptButton = save;
            CancelButton = cancel;
            UI.ApplyControlTree(this);
        }

        static Control FieldInput(TrackerField field, string value)
        {
            if (field.Type == TrackerFieldType.Checkbox)
                return new CheckBox { Checked = value == "true", Text = "Yes" };
            if (field.Type == TrackerFieldType.Date)
            {
                DateTime parsed;
                bool has = DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed) &&
                    parsed >= DateTimePicker.MinimumDateTime && parsed <= DateTimePicker.MaximumDateTime;
                return new DateTimePicker { Format = DateTimePickerFormat.Short, ShowCheckBox = true, Value = has ? parsed : DateTime.Today, Checked = has };
            }
            decimal number;
            if (field.Type == TrackerFieldType.Number && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out number))
                value = number.ToString(CultureInfo.CurrentCulture);
            return new TextBox { Text = value, MaxLength = 300 };
        }

        void Commit()
        {
            if (String.IsNullOrWhiteSpace(title.Text))
            {
                title.Focus();
                return;
            }
            var entry = new TrackerRecord
            {
                Title = title.Text.Trim(),
                Date = date.Value.Date,
                StatusId = ((TrackerStatus)status.SelectedItem).Id,
                Notes = notes.Text.Trim()
            };
            bool modified = original == null || entry.Title != original.Title || entry.Date != original.Date || entry.StatusId != original.StatusId || entry.Notes != original.Notes;
            if (original != null)
            {
                entry.Id = original.Id;
                entry.History.AddRange(original.History);
                var hidden = new HashSet<string>(tracker.Fields.Where(item => !item.Visible).Select(item => item.Id));
                entry.Values.AddRange(original.Values.Where(item => hidden.Contains(item.FieldId)));
            }
            foreach (var pair in inputs)
            {
                var field = pair.Key;
                var input = pair.Value;
                string value;
                if (field.Type == TrackerFieldType.Date)
                {
                    var picker = (DateTimePicker)input;
                    value = picker.Checked ? picker.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
                }
                else if (field.Type == TrackerFieldType.Checkbox)
                    value = ((CheckBox)input).Checked ? "true" : "false";
                else
                {
                    value = input.Text.Trim();
                    if (field.Type == TrackerFieldType.Number && value.Length > 0)
                    {
                        decimal number;
                        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out number))
                        {
                            MessageBox.Show(this, "Enter a number for " + field.Name + ".", Text);
                            input.Focus();
                            return;
                        }
                        value = number.ToString(CultureInfo.InvariantCulture);
                    }
                }
                if (original != null && value != original.ValueFor(field.Id))
                    modified = true;
                if (value.Length > 0)
                    entry.Values.Add(new TrackerValue { FieldId = field.Id, Value = value });
            }
            if (modified || entry.History.Count == 0)
                entry.History.Add(new TrackerUpdate { TimeUtc = DateTime.UtcNow, Status = tracker.StatusName(entry.StatusId), Notes = entry.Notes });
            Result = entry;
            DialogResult = DialogResult.OK;
        }
    }
}
