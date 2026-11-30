using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using Microsoft.Win32;

namespace LongTimer
{
    static class ToastRegistration
    {
        public const string AppId = "LongTimer.Desktop.Timer";
        static readonly Guid propertySet = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
        static readonly Guid toastIdentity = new Guid("AADAB5D1-4A93-48D8-B190-8D65FDAA161B");

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

        public static void IdentifyProcess()
        {
            SetCurrentProcessExplicitAppUserModelID(AppId);
        }

        public static void EnsureRegistered(string executable)
        {
            try
            {
                if (String.IsNullOrEmpty(executable))
                    return;

                string iconDir = Path.GetDirectoryName(executable) ?? AppContext.BaseDirectory;
                using (var app = Registry.CurrentUser.CreateSubKey(@"Software\Classes\AppUserModelId\" + AppId))
                {
                    if (app != null)
                    {
                        app.SetValue("DisplayName", "Long Timer");
                        app.SetValue("IconUri", Path.Combine(iconDir, "LongTimer.ico"));
                    }
                }

                using (var protocol = Registry.CurrentUser.CreateSubKey(@"Software\Classes\longtimer-desktop"))
                {
                    if (protocol != null)
                    {
                        protocol.SetValue(null, "URL:Long Timer Activity");
                        protocol.SetValue("URL Protocol", "");
                        using (var command = protocol.CreateSubKey(@"shell\open\command"))
                        {
                            if (command != null)
                                command.SetValue(null, "\"" + executable + "\" \"%1\"");
                        }
                    }
                }

                string shortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Long Timer.lnk");
                if (File.Exists(shortcut))
                    Install(shortcut, executable);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine("Toast registration: " + ex.Message);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PropertyKey
        {
            public Guid Set; public uint Id;
        }

        [StructLayout(LayoutKind.Explicit, Size = 24)]
        struct Value
        {
            [FieldOffset(0)] public ushort Type;
            [FieldOffset(8)] public IntPtr Pointer;
        }

        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore
        {
            void GetCount(out uint count);
            void GetAt(uint index, out PropertyKey key);
            void GetValue(ref PropertyKey key, out Value value);
            void SetValue(ref PropertyKey key, ref Value value);
            void Commit();
        }

        public static void Install(string shortcut, string executable)
        {
            var link = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046")));
            try
            {
                var file = (IPersistFile)link;
                file.Load(shortcut, 2);
                var properties = (IPropertyStore)link;
                var appId = new PropertyKey { Set = propertySet, Id = 5 };
                var activator = new PropertyKey { Set = propertySet, Id = 26 };
                var appValue = new Value { Type = 31, Pointer = Marshal.StringToCoTaskMemUni(AppId) };
                var identityValue = new Value { Type = 72, Pointer = Marshal.AllocCoTaskMem(16) };
                try
                {
                    Marshal.StructureToPtr(toastIdentity, identityValue.Pointer, false);
                    properties.SetValue(ref appId, ref appValue);
                    // The shortcut identity enables Notification Center history. All click actions use the protocol below.
                    properties.SetValue(ref activator, ref identityValue);
                    properties.Commit();
                    file.Save(shortcut, true);
                }
                finally
                {
                    Marshal.FreeCoTaskMem(appValue.Pointer);
                    Marshal.FreeCoTaskMem(identityValue.Pointer);
                }
            }
            finally
            {
                Marshal.FinalReleaseComObject(link);
            }
            string iconDir = Path.GetDirectoryName(executable) ?? AppContext.BaseDirectory;
            using (var app = Registry.CurrentUser.CreateSubKey(@"Software\Classes\AppUserModelId\" + AppId))
            {
                app.SetValue("DisplayName", "Long Timer");
                app.SetValue("IconUri", Path.Combine(iconDir, "LongTimer.ico"));
            }
            using (var protocol = Registry.CurrentUser.CreateSubKey(@"Software\Classes\longtimer-desktop"))
            {
                protocol.SetValue(null, "URL:Long Timer Activity");
                protocol.SetValue("URL Protocol", "");
                using (var command = protocol.CreateSubKey(@"shell\open\command"))
                    command.SetValue(null, "\"" + executable + "\" \"%1\"");
            }
        }
    }
}
