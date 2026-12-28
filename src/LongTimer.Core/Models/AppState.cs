using System;
using System.Collections.Generic;

namespace LongTimer
{
    /// <summary>Saved floating overlay placement relative to a monitor's working area.</summary>
    public class PopupPlace
    {
        public string Key;
        public string Monitor;
        public string Style;
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public List<string> Ids = new List<string>();
    }

    /// <summary>Application color theme preference.</summary>
    public enum AppThemeMode
    {
        System = 0,
        Light = 1,
        Dark = 2
    }

    /// <summary>Root serializable application state holding timers, reminders, trackers, and preferences.</summary>
    public partial class AppState
    {
        public List<SnoozedAlert> Snoozes = new List<SnoozedAlert>();
        public List<PopupPlace> OpenWindows = new List<PopupPlace>();
        public PopupPlace StopwatchWindow;
        public int StopwatchPopupStyle = 1;
        public bool RestoreWindows;
        public AppThemeMode ThemeMode = AppThemeMode.System;
        public int AccentArgb;
        public DateTime LastStatusBootUtc;
        public int PopupStyle;
        public int PopupOpacity = 100;
        public bool PopupClickThrough;
        public List<string> PopupTimerIds = new List<string>();
        public bool SeparatePopups;
        public bool PopupConfigured;
        public List<Countdown> Timers = new List<Countdown>();
        public List<Reminder> Reminders = new List<Reminder>();
        public List<Notice> History = new List<Notice>();
        public List<TrackerDefinition> Trackers = new List<TrackerDefinition>();
        public NotificationSound AlertSound = NotificationSound.WindowsDefault;
        public NotificationSound StatusUpdateSound = NotificationSound.SoftChime;
        public bool Sound = true;
        public bool WindowsNotifications = true;
        public bool Topmost;
        public bool KeepAwake;
        public bool KeepDisplay;
        public bool CheckForUpdatesOnStartup;
        public double StopwatchMs;
        public List<string> Laps = new List<string>();

        /// <summary>Schedules a snoozed notification for re-delivery after <paramref name="minutes"/>.</summary>
        public void QueueSnooze(string title, string message, int minutes, DateTime now)
        {
            if (minutes < 1 || minutes > 1440)
                throw new ArgumentOutOfRangeException("minutes");
            Snoozes.Add(new SnoozedAlert { Title = title, Message = message, DueUtc = now.AddMinutes(minutes) });
        }

        /// <summary>Moves all due snoozed alerts into <paramref name="notices"/> and removes them from the queue.</summary>
        public void TakeDueSnoozes(DateTime now, List<Notice> notices)
        {
            foreach (var item in Snoozes.FindAll(a => a.DueUtc <= now))
            {
                notices.Add(new Notice { Title = item.Title, Message = item.Message });
                Snoozes.Remove(item);
            }
        }
    }
}
