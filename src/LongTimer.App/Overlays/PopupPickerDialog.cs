using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LongTimer
{
    internal enum PopupLayout
    {
        Tiny, Compact, LargeDigits
    }

    internal static class PopupLayouts
    {
        public static string Name(PopupLayout layout)
        {
            return layout == PopupLayout.Tiny ? "Tiny" : layout == PopupLayout.Compact ? "Medium" : "Large";
        }
    }

    internal struct StopwatchReading
    {
        public readonly string Time;
        public readonly bool Running;
        public readonly int Laps;
        public StopwatchReading(string time, bool running, int laps)
        {
            Time = time;
            Running = running;
            Laps = laps;
        }
    }

    internal sealed class PopupPicker : Form
    {
        readonly ListView timers;
        readonly RadioButton separate;
        readonly NumericUpDown opacity;
        readonly CheckBox clickThrough;
        public int OpacityPercent
        {
            get
            {
                return (int)opacity.Value;
            }
        }
        public bool ClickThrough
        {
            get
            {
                return clickThrough.Checked;
            }
        }
        readonly RadioButton[] layoutButtons = new RadioButton[3];
        public PopupLayout LayoutChoice
        {
            get
            {
                return (PopupLayout)Array.FindIndex(layoutButtons, b => b.Checked);
            }
        }
        public List<string> SelectedIds
        {
            get
            {
                return timers.CheckedItems.Cast<ListViewItem>().Select(row => (string)row.Tag).ToList();
            }
        }
        public bool Separate
        {
            get
            {
                return separate.Checked;
            }
        }

        public PopupPicker(IEnumerable<Countdown> available, IEnumerable<string> picked, bool split, PopupLayout layout = PopupLayout.Tiny, int opacityPercent = 100, bool passClicks = false)
        {
            var selected = new HashSet<string>(picked);
            Text = "Timer popups";
            Font = new Font("Segoe UI", 10);
            ForeColor = UI.Green;
            BackColor = UI.CardBg;
            UI.SetSurface(this, SurfaceRole.Card);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterParent;
            ShowIcon = false;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(603, 530);
            MinimumSize = new Size(617, 510);
            Padding = new Padding(20);
            var title = UI.Label("Choose timers", 16);
            title.AutoSize = false;
            title.Dock = DockStyle.Top;
            title.Height = 45;
            timers = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                CheckBoxes = true,
                FullRowSelect = true,
                MultiSelect = false,
                HideSelection = false,
                AccessibleName = "Timers to show in popups"
            };
            UI.StyleListView(timers);
            timers.Columns.Add("Timer", 255);
            timers.Columns.Add("Status", 75);
            timers.Columns.Add("Remaining", 121);
            foreach (var timer in available)
            {
                var row = new ListViewItem(timer.Name) { Tag = timer.Id, Checked = selected.Contains(timer.Id) };
                row.SubItems.Add(timer.Status);
                row.SubItems.Add(Countdown.Format(timer.Remaining(DateTime.UtcNow)));
                timers.Items.Add(row);
            }
            EventHandler fitColumns = (o, e) =>
            {
                int contentWidth = timers.ClientSize.Width - SystemInformation.VerticalScrollBarWidth;
                if (contentWidth <= 0)
                    return;
                timers.Columns[1].Width = contentWidth * 19 / 100;
                timers.Columns[2].Width = contentWidth * 32 / 100;
                timers.Columns[0].Width = contentWidth - timers.Columns[1].Width - timers.Columns[2].Width;
            };
            timers.SizeChanged += fitColumns;
            Shown += fitColumns;
            var choices = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(0, 13, 0, 0) };
            var combined = new RadioButton { Text = "One combined popup", AutoSize = true, Checked = !split };
            separate = new RadioButton { Text = "Separate popups", AutoSize = true, Checked = split };
            choices.Controls.Add(combined);
            choices.Controls.Add(separate);
            var gallery = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 152, WrapContents = true };
            var layouts = Enum.GetValues(typeof(PopupLayout)).Cast<PopupLayout>().Select(PopupLayouts.Name).ToArray();
            var sample = Countdown.Create("Project deadline", TimeSpan.FromDays(4), DateTime.UtcNow);
            sample.Start(DateTime.UtcNow);
            for (int i = 0; i < layouts.Length; i++)
            {
                int index = i;
                var card = new Panel { Size = new Size(174, 114), Margin = new Padding(0, 4, 10, 0), BackColor = UI.CardAltBg };
                var radio = new RadioButton { Text = layouts[i], Location = new Point(8, 7), AutoSize = true, AccessibleName = layouts[i] + " popup layout" };
                layoutButtons[i] = radio;
                card.Paint += (o, e) =>
                {
                    using (var pen = new Pen(radio.Checked ? UI.Teal : UI.CardBorder, radio.Checked ? 1.5f : 1f))
                        e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                };
                var preview = new PictureBox { Left = 7, Top = 33, Width = 160, Height = 73, SizeMode = PictureBoxSizeMode.Zoom, Cursor = Cursors.Hand };
                using (var example = new TimerPopup(new[] { sample }, id => { }, id => { }, () => { }, (PopupLayout)index))
                    preview.Image = example.CreateOverlayImage();
                preview.Disposed += (o, e) => preview.Image.Dispose();
                preview.Click += (o, e) => radio.Checked = true;
                card.Click += (o, e) => radio.Checked = true;
                radio.CheckedChanged += (o, e) =>
                {
                    if (radio.Checked)
                        foreach (var other in layoutButtons)
                            if (other != null && other != radio)
                                other.Checked = false;
                    card.BackColor = radio.Checked ? UI.SelectionBg : UI.CardAltBg;
                    card.Invalidate();
                };
                radio.Checked = index == (int)layout;
                card.Controls.Add(radio);
                card.Controls.Add(preview);
                gallery.Controls.Add(card);
            }
            gallery.SetFlowBreak(gallery.Controls[2], true);
            var hint = UI.Label("Use the tray menu to change or hide click-through popups.", 9);
            hint.Margin = new Padding(2, 6, 0, 0);
            gallery.Controls.Add(hint);
            var glass = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 43, Padding = new Padding(0, 4, 0, 0), WrapContents = false };
            opacity = new NumericUpDown
            {
                Minimum = 30,
                Maximum = 100,
                Increment = 5,
                Value = Math.Max(30, Math.Min(100, opacityPercent)),
                Width = 68,
                AccessibleName = "Opacity percent"
            };
            clickThrough = new CheckBox { Text = "Click through", AutoSize = true, Checked = passClicks, Margin = new Padding(18, 5, 0, 0) };
            glass.Controls.Add(new Label { Text = "Background opacity (%)", AutoSize = true, Margin = new Padding(2, 6, 8, 0) });
            glass.Controls.Add(opacity);
            glass.Controls.Add(clickThrough);
            var apply = UI.Primary("Show popups", (o, e) => DialogResult = DialogResult.OK);
            Action<int> update = count => { apply.Text = count == 0 ? "Close all popups" : "Show popups"; };
            update(timers.CheckedItems.Count);
            timers.ItemCheck += (o, e) => update(timers.CheckedItems.Count + (e.NewValue == CheckState.Checked ? 1 : -1));
            var cancel = UI.Button("Cancel", (o, e) => DialogResult = DialogResult.Cancel);
            var actions = UI.Row(apply, cancel);
            actions.Dock = DockStyle.Bottom;
            Controls.Add(timers);
            Controls.Add(title);
            Controls.Add(gallery);
            Controls.Add(choices);
            Controls.Add(glass);
            Controls.Add(actions);
            AcceptButton = apply;
            CancelButton = cancel;
            UI.ApplyControlTree(this);
            Shown += (o, e) => UI.MatchTitleBar(this);
        }
    }
}
