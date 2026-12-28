using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LongTimer
{
    sealed class TrackerDesignDialog : Form
    {
        readonly TrackerDefinition original;
        readonly TextBox name, titleLabel, dateLabel;
        readonly DataGridView fields, statuses;
        readonly TabControl tabs;
        public TrackerDefinition Result
        {
            get; private set;
        }
        public bool DeleteRequested
        {
            get; private set;
        }

        public TrackerDesignDialog(TrackerDefinition current)
        {
            original = current ?? TrackerDefinition.Create();
            Text = current == null ? "New tracker" : "Edit tracker";
            Font = new Font("Segoe UI", 10);
            BackColor = UI.CardBg;
            UI.SetSurface(this, SurfaceRole.Card);
            ForeColor = UI.Green;
            ClientSize = new Size(565, 466);
            Padding = new Padding(16);
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = false;
            HandleCreated += (o, e) => UI.MatchTitleBar(this);
            tabs = new ThemedTabControl { Dock = DockStyle.Fill };
            var general = new TabPage("Tracker") { BackColor = UI.CardBg };
            var stack = UI.Stack();
            stack.Padding = new Padding(14);
            name = new TextBox { Text = original.Name ?? "", MaxLength = 70 };
            titleLabel = new TextBox { Text = original.TitleLabel, MaxLength = 40 };
            dateLabel = new TextBox { Text = original.DateLabel, MaxLength = 40 };
            stack.Controls.Add(UI.Field("Tracker name", name, 350));
            stack.Controls.Add(UI.Field("Record title label", titleLabel, 350));
            stack.Controls.Add(UI.Field("Record date label", dateLabel, 350));
            general.Controls.Add(stack);
            tabs.TabPages.Add(general);

            fields = SchemaGrid();
            fields.Columns.Add("FieldName", "Field name");
            var types = new DataGridViewComboBoxColumn { HeaderText = "Type", FlatStyle = FlatStyle.Flat, FillWeight = 65 };
            types.Items.AddRange(Enum.GetNames(typeof(TrackerFieldType)));
            fields.Columns.Add(types);
            fields.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Visible", FillWeight = 46 });
            foreach (var field in original.Fields)
            {
                var row = fields.Rows[fields.Rows.Add(field.Name, field.Type.ToString(), field.Visible)];
                row.Tag = field.Id;
                if (original.Records.Any(record => record.ValueFor(field.Id).Length > 0))
                    row.Cells[1].ReadOnly = true;
            }
            fields.DataError += (o, e) => { e.ThrowException = false; };
            AddSchemaTab("Fields", fields, "Add field", () => fields.Rows.Add("", TrackerFieldType.Text.ToString(), true),
             row => original.Records.Any(record => record.ValueFor((string)row.Tag).Length > 0));

            statuses = SchemaGrid();
            statuses.Columns.Add("StatusName", "Status name");
            statuses.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Complete", FillWeight = 52 });
            foreach (var status in original.Statuses)
                statuses.Rows[statuses.Rows.Add(status.Name, status.Complete)].Tag = status.Id;
            AddSchemaTab("Statuses", statuses, "Add status", () => statuses.Rows.Add("", false),
             row => original.Records.Any(record => record.StatusId == (string)row.Tag));
            Controls.Add(tabs);
            var save = UI.Primary("Save tracker", (o, e) => Commit());
            var cancel = UI.Button("Cancel", (o, e) => DialogResult = DialogResult.Cancel);
            var actions = UI.Row(save, cancel);
            actions.Dock = DockStyle.Bottom;
            actions.Padding = new Padding(0, 10, 0, 0);
            if (current != null)
                actions.Controls.Add(UI.Button("Delete tracker", (o, e) =>
                {
                    if (MessageBox.Show(this, "Delete this tracker and its " + original.Records.Count + " records?", "Delete tracker", MessageBoxButtons.YesNo) != DialogResult.Yes)
                        return;
                    DeleteRequested = true;
                    DialogResult = DialogResult.OK;
                }));
            Controls.Add(actions);
            AcceptButton = save;
            CancelButton = cancel;
            UI.ApplyControlTree(this);
        }

        static DataGridView SchemaGrid()
        {
            var grid = UI.Grid();
            grid.ReadOnly = false;
            grid.EditMode = DataGridViewEditMode.EditOnEnter;
            grid.CurrentCellDirtyStateChanged += (o, e) =>
            {
                if (grid.IsCurrentCellDirty && (grid.CurrentCell is DataGridViewCheckBoxCell || grid.CurrentCell is DataGridViewComboBoxCell))
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            return grid;
        }

        void AddSchemaTab(string title, DataGridView grid, string addLabel, Func<int> add, Func<DataGridViewRow, bool> inUse)
        {
            var page = new TabPage(title) { BackColor = UI.CardBg, Padding = new Padding(12) };
            var insert = UI.Button(addLabel, (o, e) =>
            {
                grid.EndEdit();
                int index = add();
                grid.CurrentCell = grid.Rows[index].Cells[0];
                grid.Focus();
                grid.BeginEdit(true);
            });
            var remove = UI.Button("Remove selected", (o, e) =>
            {
                if (grid.SelectedRows.Count == 0)
                    return;
                var row = grid.SelectedRows[0];
                if (row.Tag != null && inUse(row))
                {
                    MessageBox.Show(this, title == "Fields" ? "This field contains data. Turn off Visible to hide it." : "Move the records to another status before removing this status.", Text);
                    return;
                }
                grid.Rows.Remove(row);
            });
            var bar = UI.Row(insert, remove);
            bar.Dock = DockStyle.Top;
            page.Controls.Add(grid);
            page.Controls.Add(bar);
            tabs.TabPages.Add(page);
        }

        static string CellText(DataGridViewRow row, int column)
        {
            return Convert.ToString(row.Cells[column].Value).Trim();
        }

        void Commit()
        {
            fields.EndEdit();
            statuses.EndEdit();
            var newFields = new List<TrackerField>();
            foreach (DataGridViewRow row in fields.Rows)
            {
                TrackerFieldType parsedType;
                var field = new TrackerField
                {
                    Name = CellText(row, 0),
                    Type = Enum.TryParse(CellText(row, 1), out parsedType) ? parsedType : TrackerFieldType.Text,
                    Visible = Convert.ToBoolean(row.Cells[2].Value)
                };
                if (row.Tag != null)
                    field.Id = (string)row.Tag;
                newFields.Add(field);
            }
            var newStatuses = new List<TrackerStatus>();
            foreach (DataGridViewRow row in statuses.Rows)
            {
                var status = new TrackerStatus { Name = CellText(row, 0), Complete = Convert.ToBoolean(row.Cells[1].Value) };
                if (row.Tag != null)
                    status.Id = (string)row.Tag;
                newStatuses.Add(status);
            }
            var result = new TrackerDefinition
            {
                Id = original.Id,
                Name = name.Text.Trim(),
                TitleLabel = titleLabel.Text.Trim(),
                DateLabel = dateLabel.Text.Trim(),
                Fields = newFields,
                Statuses = newStatuses,
                Records = original.Records
            };
            if (!result.IsValid() || newFields.Select(field => field.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != newFields.Count ||
             newStatuses.Select(status => status.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != newStatuses.Count)
            {
                MessageBox.Show(this, "Give the tracker and each field a name. Add at least one status and use distinct field and status names.", Text);
                return;
            }
            Result = result;
            DialogResult = DialogResult.OK;
        }
    }
}
