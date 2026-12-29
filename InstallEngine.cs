using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace IcsDesktopSetup
{
    public static class OfficeInstaller
    {
        public static Task<bool> InstallSharedAsync(string officeFolder, IProgress<string> log, CancellationToken token)
        {
            return Task.Run(() => InstallShared(officeFolder, log, token), token);
        }

        public static bool IsValidOfficeFolder(string folder)
        {
            return !string.IsNullOrWhiteSpace(folder)
                && File.Exists(Path.Combine(folder, "setup.exe"))
                && File.Exists(Path.Combine(folder, "install.xml"));
        }

        private static bool InstallShared(string officeFolder, IProgress<string> log, CancellationToken token)
        {
            string setup = Path.Combine(officeFolder, "setup.exe");
            string config = Path.Combine(officeFolder, "install.xml");

            if (!File.Exists(setup) || !File.Exists(config))
            {
                log.Report("مجلد Office لازم يكون فيه setup.exe و install.xml.");
                return false;
            }

            log.Report("تثبيت Office Shared Features من " + officeFolder);
            log.Report("الأمر: setup.exe /config install.xml");

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = setup,
                    Arguments = "/config \"" + config + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = officeFolder
                };

                using Process? process = Process.Start(startInfo);
                if (process == null)
                {
                    log.Report("مقدرتش أشغّل Office setup.exe.");
                    return false;
                }

                process.WaitForExit();
                token.ThrowIfCancellationRequested();
                log.Report("Office setup خلص بكود " + process.ExitCode.ToString() + ".");

                if (process.ExitCode != 0 && process.ExitCode != 3010 && process.ExitCode != 1641)
                {
                    log.Report("كود غير متوقع من Office setup، فالتثبيت ما اتعتمدش.");
                    return false;
                }
            }
            catch (Exception ex)
            {
                log.Report("فشل تشغيل Office setup: " + ex.Message);
                return false;
            }

            return VerifyMso(log, token);
        }

        private static bool VerifyMso(IProgress<string> log, CancellationToken token)
        {
            for (int attempt = 0; attempt < 15; attempt++)
            {
                token.ThrowIfCancellationRequested();
                string? path = OfficeCheck.MsoDllPath();
                if (path != null)
                {
                    log.Report("اتأكدت إن mso.dll موجود: " + path);
                    return true;
                }

                Thread.Sleep(2000);
            }

            log.Report("mso.dll لسه مش موجود في " + OfficeCheck.MsoDllExpectedPath() + "، فالتثبيت ما اتمش.");
            return false;
        }
    }
}
