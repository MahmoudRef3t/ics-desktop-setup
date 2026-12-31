using System;
using System.IO;
using System.Threading;
using Microsoft.Win32;

namespace FakeSetup
{
    /// <summary>
    /// Stands in for Office setup.exe in the automated tests, so the install path can be
    /// exercised on a machine that has no Office. FAKESETUP_MODE picks what it does:
    /// ok = install (mso.dll + the registry key), lie = exit 0 without installing anything,
    /// fail = exit 3, slow = wait, then exit 0 without installing.
    /// </summary>
    internal static class Program
    {
        private static int Main()
        {
            string mode = Environment.GetEnvironmentVariable("FAKESETUP_MODE") ?? "ok";

            if (mode == "slow")
            {
                Thread.Sleep(25000);
                return 0;
            }

            if (mode == "fail")
            {
                return 3;
            }

            if (mode == "lie")
            {
                return 0;
            }

            string root = Environment.GetEnvironmentVariable("FAKESETUP_ROOT");
            if (string.IsNullOrEmpty(root))
            {
                root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            }

            string folder = Path.Combine(root, "Common Files", "Microsoft Shared", "OFFICE14");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "mso.dll"), "fake mso.dll written by the test double");

            string testKey = Environment.GetEnvironmentVariable("FAKESETUP_REGKEY");
            if (!string.IsNullOrEmpty(testKey))
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(testKey))
                {
                    key.SetValue("Path", folder);
                }
            }
            else
            {
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Office\14.0\Common\InstallRoot"))
                {
                    key.SetValue("Path", folder);
                }
            }

            return 0;
        }
    }
}
