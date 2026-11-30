using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace LongTimer
{
    static class WindowsNotice
    {
        public const string OpenActivity = "longtimer-desktop:activity";

        public static string Content(string title, string message)
        {
            return "<toast activationType=\"protocol\" launch=\"" + OpenActivity + "\">" +
             "<visual><binding template=\"ToastGeneric\"><text>" + SecurityElement.Escape(title) + "</text>" +
             "<text>" + SecurityElement.Escape(message) + "</text></binding></visual>" +
             "<actions><action content=\"Open activity\" activationType=\"protocol\" arguments=\"" + OpenActivity + "\"/></actions>" +
             "<audio silent=\"true\"/></toast>";
        }

        public static bool TryShow(string title, string message, string tag = null)
        {
            try
            {
                var notifier = ToastNotificationManager.CreateToastNotifier(ToastRegistration.AppId);
                try
                {
                    if (notifier.Setting != NotificationSetting.Enabled)
                        return false;
                }
                catch (COMException ex) when (ex.HResult == unchecked((int)0x80070490))
                {
                    // Windows may not have created the sender settings entry before the first toast.
                }
                var document = new XmlDocument();
                document.LoadXml(Content(title, message));
                var notification = new ToastNotification(document);
                if (tag != null)
                    notification.Tag = tag;
                notifier.Show(notification);
                return true;
            }
            catch (Exception error)
            {
                Trace.WriteLine("Windows notification: " + (error.InnerException ?? error).Message);
                return false;
            }
        }

        public static bool VerifyDelivery()
        {
            const string tag = "lt-smoke";
            if (!TryShow("Long Timer", "Windows notifications are ready.", tag))
                return false;
            var history = ToastNotificationManager.History.GetHistory(ToastRegistration.AppId);
            foreach (var item in history)
                if (item.Tag == tag)
                    return true;
            return false;
        }
    }
}
