using System;
using System.IO;
using System.Linq;
using System.Xml;
using Xunit;

namespace LongTimer.Core.Tests
{
    public class PersistenceTests
    {
        static readonly DateTime Now = new DateTime(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);

        static string TempXmlPath(string prefix)
        {
            return Path.Combine(Path.GetTempPath(), "LongTimer-" + prefix + "-" + Guid.NewGuid().ToString("N") + ".xml");
        }

        static void Cleanup(string path)
        {
            if (File.Exists(path))
                File.Delete(path);
            if (File.Exists(path + ".bak"))
                File.Delete(path + ".bak");
        }

        [Fact]
        public void StateStore_RoundtripsTimersBreaksSoundsAndAppearance()
        {
            string path = TempXmlPath("roundtrip");
            try
            {
                var timer = Countdown.Create("Routine", TimeSpan.FromHours(2), Now);
                timer.SetRepeat(new TimerRepeat { StartMinute = 9 * 60, DurationTicks = TimeSpan.FromHours(2).Ticks, NotifyAtStart = true }, Now);
                timer.FinishSound = NotificationSound.DoubleBeep;
                timer.SetBreaks(new[] { 15, 30 }, Now);
                timer.StatusOnWake = timer.StatusOnStartup = true;
                timer.StatusSchedules.Add(new StatusSchedule { Cadence = StatusCadence.Weekly, Weekday = 1, MinuteOfDay = 540, LastDeliveredUtc = Now });

                var state = new AppState
                {
                    ThemeMode = AppThemeMode.Dark,
                    AccentArgb = 123,
                    LastStatusBootUtc = Now,
                    AlertSound = NotificationSound.Alarm,
                    StatusUpdateSound = NotificationSound.Silent
                };
                state.Timers.Add(timer);
                state.Reminders.Add(new Reminder { Kind = "Daily", Hour = 10, Minute = 15 });

                Store.Save(path, state);
                var loaded = Store.Load(path);

                Assert.Equal(AppThemeMode.Dark, loaded.ThemeMode);
                Assert.Equal(123, loaded.AccentArgb);
                Assert.Equal(Now, loaded.LastStatusBootUtc);
                Assert.Equal(NotificationSound.Alarm, loaded.AlertSound);
                Assert.Equal(NotificationSound.Silent, loaded.StatusUpdateSound);
                Assert.Single(loaded.Timers);
                Assert.Equal(NotificationSound.DoubleBeep, loaded.Timers[0].FinishSound);
                Assert.True(loaded.Timers[0].Repeat.NotifyAtStart);
                Assert.Equal(2, loaded.Timers[0].Breaks.Count);
                Assert.Single(loaded.Timers[0].StatusSchedules);
            }
            finally
            {
                Cleanup(path);
            }
        }

        [Fact]
        public void StateStore_RecoversFromBackupWhenPrimaryCorruptedOrMissing()
        {
            string path = TempXmlPath("backup");
            try
            {
                var state = new AppState();
                state.Timers.Add(Countdown.Create("First", TimeSpan.FromMinutes(10), Now));
                Store.Save(path, state);
                state.Timers[0].Name = "Second save";
                Store.Save(path, state);

                File.WriteAllText(path, "corrupted xml <<<");
                var recoveredFromCorrupt = Store.Load(path);
                Assert.Single(recoveredFromCorrupt.Timers);
                Assert.Contains("backup", Store.LastWarning);

                File.Delete(path);
                var recoveredFromMissing = Store.Load(path);
                Assert.Single(recoveredFromMissing.Timers);
                Assert.Contains("backup", Store.LastWarning);
            }
            finally
            {
                Cleanup(path);
            }
        }

        [Fact]
        public void StateStore_RejectsInvalidStateOnSaveOrLoad()
        {
            string path = TempXmlPath("invalid-state");
            try
            {
                var invalidState = new AppState();
                invalidState.Timers.Add(new Countdown { Id = "bad-1", Name = "Zero", DurationTicks = 0 });
                Assert.Throws<ArgumentException>(() => Store.Save(path, invalidState));

                string corruptXml = @"<?xml version=""1.0"" encoding=""utf-8""?>
<AppState>
  <Reminders>
    <Reminder>
      <Id>bad-rem</Id>
      <Name>Invalid</Name>
      <Kind>HourlyBogus</Kind>
    </Reminder>
  </Reminders>
</AppState>";
                File.WriteAllText(path, corruptXml);

                var loaded = Store.Load(path);
                Assert.Empty(loaded.Reminders);
                Assert.Contains("fresh session", Store.LastWarning);
            }
            finally
            {
                Cleanup(path);
            }
        }

        [Fact]
        public void StateStore_SupportsRelativeFileNameWithoutDirectory()
        {
            string originalDir = Directory.GetCurrentDirectory();
            string tempDir = Path.Combine(Path.GetTempPath(), "LongTimer-Rel-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                Directory.SetCurrentDirectory(tempDir);
                var state = new AppState();
                state.Timers.Add(Countdown.Create("Relative", TimeSpan.FromMinutes(5), Now));
                Store.Save("relative-state.xml", state);
                var loaded = Store.Load("relative-state.xml");
                Assert.Single(loaded.Timers);
            }
            finally
            {
                Directory.SetCurrentDirectory(originalDir);
                Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void StateStore_ProhibitsDtdAndXxePayloads()
        {
            string path = TempXmlPath("dtd");
            try
            {
                string dtdXml = @"<?xml version=""1.0"" encoding=""utf-8""?>
<!DOCTYPE foo [ <!ENTITY xxe ""test""> ]>
<AppState>
  <Timers />
</AppState>";
                File.WriteAllText(path, dtdXml);

                var ex = Assert.Throws<InvalidOperationException>(() => Store.Import(path));
                Assert.IsType<XmlException>(ex.InnerException);

                var loaded = Store.Load(path);
                Assert.Empty(loaded.Timers);
                Assert.Contains("fresh session", Store.LastWarning);
            }
            finally
            {
                Cleanup(path);
            }
        }

        [Fact]
        public void StateStore_RejectsNullElementsAndNullCollections()
        {
            string path = TempXmlPath("null-item");
            try
            {
                string nullItemXml = @"<?xml version=""1.0"" encoding=""utf-8""?>
<AppState xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"">
  <Timers>
    <Countdown xsi:nil=""true"" />
  </Timers>
</AppState>";
                File.WriteAllText(path, nullItemXml);

                Assert.Throws<InvalidDataException>(() => Store.Import(path));
                Assert.Throws<InvalidDataException>(() => Store.Validate(new AppState { Snoozes = null }));
            }
            finally
            {
                Cleanup(path);
            }
        }

        [Fact]
        public void StateStore_DefaultsLegacyXmlWithoutThemeModeToSystemAndRejectsInvalidThemeMode()
        {
            string path = TempXmlPath("theme-mode");
            try
            {
                string legacyXml = @"<?xml version=""1.0"" encoding=""utf-8""?>
<AppState>
  <AccentArgb>-9814367</AccentArgb>
  <Timers />
</AppState>";
                File.WriteAllText(path, legacyXml);

                var loaded = Store.Load(path);
                Assert.Equal(AppThemeMode.System, loaded.ThemeMode);
                Assert.Equal(-9814367, loaded.AccentArgb);

                var lightState = new AppState { ThemeMode = AppThemeMode.Light };
                Store.Save(path, lightState);
                Assert.Equal(AppThemeMode.Light, Store.Load(path).ThemeMode);

                Assert.Throws<InvalidDataException>(() => Store.Validate(new AppState { ThemeMode = (AppThemeMode)99 }));
            }
            finally
            {
                Cleanup(path);
            }
        }
    }
}
