using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;

namespace IcsDesktopSetup
{
    internal static class Elevation
    {
        public static bool IsElevated()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static bool TryRelaunch(string arguments, out string error)
        {
            error = string.Empty;
            try
            {
                ProcessStartInfo info = new ProcessStartInfo
                {
                    FileName = Process.GetCurrentProcess().MainModule.FileName,
                    Arguments = arguments,
                    UseShellExecute = true,
                    Verb = "runas",
                    WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory
                };

                Process.Start(info);
                return true;
            }
            catch (Win32Exception ex)
            {
                error = ex.NativeErrorCode == 1223
                    ? "انت لغيت طلب صلاحيات المسؤول (UAC)، فالتسطيب ما اشتغلش. دوس تاني واقبل الطلب."
                    : "مقدرتش أرفع صلاحيات البرنامج: " + ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                error = "مقدرتش أرفع صلاحيات البرنامج: " + ex.Message;
                return false;
            }
        }
    }
}
