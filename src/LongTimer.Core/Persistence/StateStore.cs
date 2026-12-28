using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace LongTimer
{
    /// <summary>
    /// Atomic XML persistence store with schema validation and automatic <c>.bak</c> recovery.
    /// </summary>
    public static class Store
    {
        static readonly XmlSerializer Serializer = new XmlSerializer(typeof(AppState));
        public static string LastWarning = "";

        static AppState Read(string path)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersFromEntities = 1024
            };
            using (var f = File.OpenRead(path))
            using (var reader = XmlReader.Create(f, settings))
            {
                var s = (AppState)Serializer.Deserialize(reader);
                Validate(s);
                return s;
            }
        }

        /// <summary>Validates deserialized application state invariants before use or persistence.</summary>
        public static void Validate(AppState s)
        {
            if (s == null || s.Timers == null || s.Reminders == null || s.History == null || s.Laps == null ||
                s.Snoozes == null || s.OpenWindows == null || s.PopupTimerIds == null ||
                s.Timers.Count > 1000 || s.Reminders.Count > 1000)
                throw new InvalidDataException("Invalid timer data.");

            if (s.Snoozes.Exists(item => item == null) ||
                s.History.Exists(item => item == null) ||
                s.Laps.Exists(item => item == null) ||
                s.OpenWindows.Exists(item => item == null || item.Ids == null))
                throw new InvalidDataException("Invalid state collection item.");

            if (s.Trackers == null || s.Trackers.Exists(tracker => tracker == null || !tracker.IsValid()))
                throw new InvalidDataException("Invalid tracker data.");

            foreach (var t in s.Timers)
            {
                if (t == null)
                    throw new InvalidDataException("Invalid countdown.");
                if (t.Activities == null || t.Activities.Count > 64 || t.Activities.Exists(item => item == null || !item.IsValid()))
                    throw new InvalidDataException("Invalid timer activity.");
                if (t.Breaks == null || t.Breaks.Count > 64 || t.Breaks.Exists(item => item == null || item.AfterMinutes < 1 || item.AfterMinutes > BreakReminder.MaximumMinutes))
                    throw new InvalidDataException("Invalid break reminder.");
                if (t.Repeat != null && !t.Repeat.IsValid())
                    throw new InvalidDataException("Invalid timer repeat schedule.");
                if (t.StatusSchedules == null || t.StatusSchedules.Count > 64 || t.StatusSchedules.Exists(rule => rule == null || !rule.IsValid()))
                    throw new InvalidDataException("Invalid timer status schedule.");
                Countdown.Validate(TimeSpan.FromTicks(t.DurationTicks));
                if (t.LeftTicks < 0 || t.LeftTicks > Countdown.Maximum.Ticks || t.Name == null || t.Id == null)
                    throw new InvalidDataException("Invalid countdown.");
            }

            foreach (var r in s.Reminders)
            {
                if (r == null || r.Name == null || r.Hour < 0 || r.Hour > 23 || r.Minute < 0 || r.Minute > 59 ||
                    r.Weekday < 0 || r.Weekday > 6 || r.IntervalMinutes < 1 || r.IntervalMinutes > 525600 ||
                    Array.IndexOf(new[] { "Once", "Daily", "Weekly", "Weekdays", "Interval" }, r.Kind) < 0)
                    throw new InvalidDataException("Invalid reminder.");
            }

            if (!Enum.IsDefined(typeof(AppThemeMode), s.ThemeMode))
                throw new InvalidDataException("Invalid theme mode.");

            if (Double.IsNaN(s.StopwatchMs) || Double.IsInfinity(s.StopwatchMs) || s.StopwatchMs < 0)
                throw new InvalidDataException("Invalid stopwatch.");
        }

        /// <summary>Loads state from <paramref name="path"/>, falling back to <c>.bak</c> if corrupt or missing.</summary>
        public static AppState Load(string path)
        {
            LastWarning = "";
            if (!File.Exists(path) && !File.Exists(path + ".bak"))
                return new AppState();
            try
            {
                return Read(path);
            }
            catch (Exception)
            {
                try
                {
                    var s = Read(path + ".bak");
                    LastWarning = "Recovered settings from the backup file.";
                    return s;
                }
                catch
                {
                    LastWarning = "Settings could not be read. Original files were preserved; a fresh session was opened.";
                    return new AppState();
                }
            }
        }

        public static AppState Import(string path) => Read(path);

        /// <summary>Atomically writes <paramref name="s"/> to <paramref name="path"/> and rotates the previous file to <c>.bak</c>.</summary>
        public static void Save(string path, AppState s)
        {
            Validate(s);
            string dir = Path.GetDirectoryName(path);
            if (!String.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            string temp = path + ".tmp";
            using (var f = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                Serializer.Serialize(f, s);
                f.Flush(true);
            }
            if (File.Exists(path))
                File.Replace(temp, path, path + ".bak");
            else
                File.Move(temp, path);
        }
    }
}
