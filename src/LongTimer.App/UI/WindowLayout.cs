using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LongTimer
{
    public partial class MainForm
    {
        TableLayoutPanel timerLayout, timerSummary;
        Control timerComparison, timerProgressRow;
        Panel navigation, navigationBrand;
        Label navigationTitle;
        bool updatingLayout;
        Panel workspaceBody, workspaceHeading, actionHost;
        Card timerListCard;
        Panel timerListHeading;
        float layoutScale = 1;

        int Space(float logical)
        {
            return (int)Math.Round(logical * layoutScale);
        }

        internal static Size PreferredWindowSize(float dpi)
        {
            return new Size((int)Math.Round(1320 * dpi / 96), (int)Math.Round(880 * dpi / 96));
        }

        internal static Rectangle InitialBounds(Rectangle work, Size preferred)
        {
            int width = Math.Min(preferred.Width, Math.Max(1, work.Width - 32));
            int height = Math.Min(preferred.Height, Math.Max(1, work.Height - 32));
            return new Rectangle(work.X + (work.Width - width) / 2, work.Y + (work.Height - height) / 2, width, height);
        }

        void FitToWorkingArea()
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            float dpi;
            using (var graphics = CreateGraphics())
                dpi = graphics.DpiX;
            layoutScale = Math.Max(1, dpi / 96f);
            MinimumSize = new Size(Math.Min(Space(760), area.Width - 32), Math.Min(Space(550), area.Height - 32));
            Bounds = InitialBounds(area, PreferredWindowSize(dpi));
            ReflowTimerPage();
        }

        internal static int TextHeight(Control control, int padding)
        {
            return TextRenderer.MeasureText("Ag", control.Font).Height + padding;
        }

        void ReflowTimerPage()
        {
            if (updatingLayout || timerSummary == null || navigationTitle == null)
                return;
            updatingLayout = true;
            try
            {
                bool roomy = ClientSize.Width >= Space(1060) && ClientSize.Height >= Space(725);
                int gutter = Space(roomy ? 30 : 20);
                int extra = Math.Max(0, (workspaceBody.Width - Space(1080) - gutter * 2) / 2);
                workspaceBody.Padding = new Padding(gutter + extra, Space(roomy ? 24 : 14), gutter + extra, Space(roomy ? 16 : 8));
                workspaceHeading.Height = Math.Max(TextHeight(pageTitle, Space(17)), Space(roomy ? 70 : 60));
                int logoWidth = TextRenderer.MeasureText(navigationTitle.Text, navigationTitle.Font).Width;
                int inset = Space(44);
                navigation.Width = Math.Max(Space(roomy ? 178 : 152), inset + logoWidth + Space(15));
                navigationTitle.Left = inset;
                navigationTitle.Width = navigation.Width - inset - Space(8);
                navigationTitle.Height = TextHeight(navigationTitle, 4);
                navigationTitle.Top = (navigationBrand.Height - navigationTitle.Height) / 2;

                bool tall = timerLayout.ClientSize.Height >= Space(775);
                int edge = Space(roomy ? 26 : 17);
                timerHero.Padding = new Padding(edge, Space(tall ? 23 : 18), edge, Space(tall ? 20 : 14));
                leftTime.Margin = new Padding(0, 0, Space(14), 0);
                usedTime.Margin = new Padding(Space(22), 0, 0, 0);
                leftTime.FitText(Space(roomy ? 7 : 4));
                usedTime.FitText(Space(roomy ? 7 : 4));
                timerComparison.Padding = new Padding(0, Space(tall ? 14 : 8), 0, Space(tall ? 10 : 3));
                units.Width = Math.Max(Space(139), timeViews.Max(view => TextRenderer.MeasureText(view, units.Font).Width) + units.Font.Height * 2 + 8);
                timerSummary.RowStyles[0].Height = Math.Max(TextHeight(units, Space(14)), TextHeight(selectedTitle, Space(14)));
                timerSummary.RowStyles[1].Height = Math.Max(leftTime.ContentHeight, usedTime.ContentHeight) + timerComparison.Padding.Vertical + 4;
                progressLabel.Height = TextHeight(progressLabel, Space(7));
                progressTrack.Height = TextHeight(progressTrack, Space(20));
                timerProgressRow.Padding = new Padding(0, 0, 0, Space(roomy ? 14 : 8));
                timerSummary.RowStyles[2].Height = timerProgressRow.Padding.Vertical + progressLabel.Height + progressTrack.Height + 3;
                int detailHeight = TextHeight(detail, Space(roomy ? 15 : 10));
                timerSummary.RowStyles[3].SizeType = SizeType.Absolute;
                timerSummary.RowStyles[3].Height = detailHeight;
                firstActivity.Height = secondActivity.Height = TextHeight(firstActivity, Space(4));
                activityStrip.Padding = new Padding(0, Space(4), 0, 0);
                int activityHeight = activityLines == 0 ? 0 : Math.Max(Space(38), firstActivity.Height * activityLines + activityStrip.Padding.Top);
                timerSummary.RowStyles[4].Height = activityHeight;
                int trackerHeight = showTrackerSummary ? Math.Max(Space(42), TextHeight(trackerSummary, Space(8))) : 0;
                timerSummary.RowStyles[5].Height = trackerHeight;
                trackerButton.Width = Math.Max(Space(132), TextRenderer.MeasureText(trackerButton.Text, trackerButton.Font).Width + Space(12));
                timerLayout.RowStyles[0].Height = timerSummary.RowStyles[0].Height + timerSummary.RowStyles[1].Height +
                 timerSummary.RowStyles[2].Height + detailHeight + activityHeight + trackerHeight + timerHero.Padding.Vertical;
                actionHost.Padding = new Padding(0, Space(roomy ? 16 : 10), 0, Space(roomy ? 16 : 10));
                FitTimerActions();
                timerActions.Height = TextHeight(toggle, Space(roomy ? 23 : 16));
                timerActions.Top = actionHost.Padding.Top;
                timerLayout.RowStyles[1].Height = timerActions.Height + actionHost.Padding.Vertical;
                FitTimerTable();
            }
            finally { updatingLayout = false; }
        }

        void FitTimerActions()
        {
            if (timerActions == null || actionHost == null)
                return;
            int width = Math.Min(actionHost.ClientSize.Width, Space(580));
            if (width > 0 && timerActions.Width != width)
                timerActions.Width = width;
        }

        void FitTimerTable()
        {
            if (timerLayout == null || timerGrid == null || timerListCard == null)
                return;
            int room = Math.Max(0, timerLayout.ClientSize.Height - (int)(timerLayout.RowStyles[0].Height + timerLayout.RowStyles[1].Height));
            bool compact = room < Space(150);
            if (timerListHeading != null)
                timerListHeading.Visible = !compact;
            timerListCard.Padding = new Padding(Space(13), Space(compact ? 4 : 13), Space(13), Space(compact ? 4 : 13));
            timerGrid.ColumnHeadersHeight = Space(compact ? 28 : 40);
            if (timerGrid.Columns.Contains("Edit"))
                timerGrid.Columns["Edit"].Width = Space(68);
            int desired = timerGrid.ColumnHeadersHeight + Math.Max(2, timerGrid.Rows.Count) * timerGrid.RowTemplate.Height +
             timerListCard.Padding.Vertical + (compact ? 0 : Space(54));
            int height = Math.Min(room, desired);
            if (height > 0 && height != timerListCard.Height)
                timerListCard.Height = height;
        }

        void EditTimerAtRow(int rowIndex)
        {
            var row = timerGrid.Rows[rowIndex];
            var item = state.Timers.Find(timer => timer.Id == (string)row.Tag);
            if (item == null)
                return;
            timerGrid.CurrentCell = row.Cells[0];
            row.Selected = true;
            EditTimer(item);
        }

        void EditTimer(Countdown item)
        {
            if (item == null)
                return;
            using (var options = new TimerOptions(item, state.AlertSound, PreviewNotificationSound, state.Trackers))
            {
                if (options.ShowDialog(this) != DialogResult.OK)
                    return;
                if (options.DeleteRequested)
                    state.Timers.Remove(item);
                Save();
                RefreshTimers();
                RefreshPopups();
            }
        }

        void ShowWorkspaceMenu(WorkspaceMenu menu, Control anchor, bool alignRight)
        {
            menu.Closed += (sender, args) => BeginInvoke((Action)(() => menu.Dispose()));
            menu.Show(anchor, new Point(alignRight ? anchor.Width : 0, anchor.Height + Space(4)),
             alignRight ? ToolStripDropDownDirection.BelowLeft : ToolStripDropDownDirection.BelowRight);
        }
    }
}
