using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LongTimer
{
    public partial class MainForm
    {
        [DllImport("kernel32.dll")] static extern ulong GetTickCount64();

        readonly Color[] accents = UI.Accents.Select(a => a.Primary).ToArray();
        ComboBox themeModeSelector;
        AccentSwatchComboBox accentSelector;
        bool syncingAppearance;
        DateTime lastResume;
        bool signInLaunch;
        readonly NotificationAudio notificationAudio = new NotificationAudio();

        void AddSoundPreference(FlowLayoutPanel stack, string label, NotificationSound selected, Action<NotificationSound> apply)
        {
            var selector = new NotificationSoundSelector(selected);
            var field = UI.Field(label, selector, 240);
            var preview = UI.Button("Preview", (o, e) => PreviewNotificationSound(selector.Tone));
            preview.AccessibleName = "Preview " + label.ToLowerInvariant();
            preview.Margin = new Padding(0, 26, 0, 0);
            preview.Enabled = selector.Tone != NotificationSound.Silent;
            selector.SelectedIndexChanged += (o, e) =>
            {
                preview.Enabled = selector.Tone != NotificationSound.Silent;
                if (!loading)
                {
                    apply(selector.Tone);
                    Save();
                }
            };
            stack.Controls.Add(UI.Row(field, preview));
        }

        void PreviewNotificationSound(NotificationSound sound)
        {
            if (!Program.Rendering && !notificationAudio.Play(sound))
                MessageBox.Show(this, "The sound could not be played. Check your Windows audio output.", "Long Timer");
        }

        void AddAppearance(FlowLayoutPanel stack)
        {
            stack.Controls.Add(UI.Label("Appearance", 16));

            themeModeSelector = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Theme mode" };
            themeModeSelector.Items.AddRange(new object[] { "Follow Windows", "Light", "Dark" });
            themeModeSelector.SelectedIndex = Math.Max(0, Math.Min(2, (int)state.ThemeMode));
            themeModeSelector.SelectedIndexChanged += (o, e) =>
            {
                if (loading || syncingAppearance)
                    return;
                state.ThemeMode = (AppThemeMode)themeModeSelector.SelectedIndex;
                ApplyAppearance();
                Save();
            };

            accentSelector = new AccentSwatchComboBox { AccessibleName = "Accent color" };
            accentSelector.SelectedIndex = UI.AccentIndexFor(state.AccentArgb);
            accentSelector.SelectedIndexChanged += (o, e) =>
            {
                if (loading || syncingAppearance)
                    return;
                state.AccentArgb = UI.Accents[accentSelector.SelectedIndex].Primary.ToArgb();
                ApplyAppearance();
                Save();
            };

            stack.Controls.Add(UI.Row(
                UI.Field("Theme mode", themeModeSelector, 210),
                UI.Field("Accent color", accentSelector, 230)));
        }

        void ApplyAppearance()
        {
            UI.ApplyTheme(state.ThemeMode, state.AccentArgb);

            syncingAppearance = true;
            try
            {
                if (themeModeSelector != null && !themeModeSelector.IsDisposed)
                    themeModeSelector.SelectedIndex = Math.Max(0, Math.Min(2, (int)state.ThemeMode));
                if (accentSelector != null && !accentSelector.IsDisposed)
                    accentSelector.SelectedIndex = UI.AccentIndexFor(state.AccentArgb);
            }
            finally
            {
                syncingAppearance = false;
            }

            SuspendLayout();
            try
            {
                UI.ApplyControlTree(this);
                if (leftTime != null)
                    leftTime.RefreshTheme();
                if (usedTime != null)
                    usedTime.RefreshTheme();
            }
            finally
            {
                ResumeLayout(false);
                Invalidate(true);
            }

            if (editor != null && !editor.IsDisposed)
                UI.ApplyControlTree(editor);

            foreach (var popup in popups.ToArray())
            {
                if (!popup.IsDisposed)
                    popup.PublishOverlay();
            }

            if (stopwatchPopup != null && !stopwatchPopup.IsDisposed)
                stopwatchPopup.PublishOverlay();
        }

        void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (state.ThemeMode != AppThemeMode.System || IsDisposed || !IsHandleCreated)
                return;
            if (e.Category != UserPreferenceCategory.General && e.Category != UserPreferenceCategory.Color && e.Category != UserPreferenceCategory.VisualStyle)
                return;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    if (!IsDisposed && !quitting)
                        ApplyAppearance();
                }));
            }
            catch (InvalidOperationException) { }
        }

        void StartStatusEvents()
        {
            if (Program.Rendering)
                return;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            var now = DateTime.UtcNow;
            DateTime boot = now.AddMilliseconds(-(double)GetTickCount64());
            if (!signInLaunch && state.LastStatusBootUtc != DateTime.MinValue && Math.Abs((boot - state.LastStatusBootUtc).TotalMinutes) < 3)
                return;
            state.LastStatusBootUtc = boot;
            var power = PowerNotices(true, now);
            Save();
            ShowStatusNotices(power);
        }

        void OnPowerModeChanged(object sender, PowerModeChangedEventArgs args)
        {
            if (args.Mode != PowerModes.Resume || IsDisposed || !IsHandleCreated)
                return;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    var now = DateTime.UtcNow;
                    if (quitting || now - lastResume < TimeSpan.FromSeconds(8))
                        return;
                    lastResume = now;
                    Tick(true);
                }));
            }
            catch (InvalidOperationException) { }
        }

        List<Notice> PowerNotices(bool startup, DateTime now)
        {
            return state.Timers.Where(t => (startup ? t.StatusOnStartup : t.StatusOnWake) && t.CanReport(now))
             .Select(t => NewStatus(t, now, startup ? "Timer status · startup" : "Timer status · wake")).ToList();
        }

        static Notice NewStatus(Countdown timer, DateTime now, string title)
        {
            return new Notice { Title = title, Message = timer.StatusMessage(now), SoftSound = timer.StatusChime };
        }

        void ShowStatusNotices(List<Notice> notices)
        {
            if (Program.Rendering)
                return;
            bool chime = false;
            foreach (var item in notices)
            {
                Notify(item.Title, item.Message, true);
                chime |= item.SoftSound;
            }
            if (state.Sound && chime)
                notificationAudio.Play(state.StatusUpdateSound);
        }
    }
}
