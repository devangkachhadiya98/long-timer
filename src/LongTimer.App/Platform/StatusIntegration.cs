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

        readonly string[] accentNames = { "Teal", "Blue", "Violet", "Rose", "Slate" };
        readonly Color[] accents = {
   Color.FromArgb(16, 126, 116), Color.FromArgb(25, 91, 167),
   Color.FromArgb(106, 62, 161), Color.FromArgb(157, 49, 87), Color.FromArgb(72, 90, 108)
  };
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
            var options = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            options.Items.AddRange(accentNames);
            options.SelectedIndex = Math.Max(0, Array.FindIndex(accents, c => c.ToArgb() == state.AccentArgb));
            options.SelectedIndexChanged += (o, e) => { state.AccentArgb = accents[options.SelectedIndex].ToArgb(); ApplyAppearance(); Save(); };
            stack.Controls.Add(UI.Field("App and title bar accent", options, 268));
        }

        void ApplyAppearance()
        {
            int index = Array.FindIndex(accents, c => c.ToArgb() == state.AccentArgb);
            var previous = UI.Teal;
            UI.Teal = accents[Math.Max(0, index)];
            foreach (var c in Descendants(this))
            {
                if (c.ForeColor.ToArgb() == previous.ToArgb())
                    c.ForeColor = UI.Teal;
                c.Invalidate();
            }
            if (leftTime != null)
                leftTime.AccentValue = true;
            if (clock != null)
                clock.ForeColor = UI.BrightAccent;
            if (swLabel != null)
                swLabel.ForeColor = UI.BrightAccent;
            UI.MatchTitleBar(this);
            if (editor != null)
                UI.MatchTitleBar(editor);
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
