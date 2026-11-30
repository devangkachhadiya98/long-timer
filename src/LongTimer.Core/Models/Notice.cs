using System;

namespace LongTimer
{
    public class Notice
    {
        public string Title;
        public string Message;
        public DateTime TimeUtc;
        public bool SoftSound;
        public NotificationSound Sound;
    }

    public class SnoozedAlert
    {
        public string Title;
        public string Message;
        public DateTime DueUtc;
    }
}
