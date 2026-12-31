using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace IcsDesktopSetup
{
    public sealed class InstallOutcome
    {
        public bool Success;
        public int ExitCode;
        public string Message = string.Empty;
        public string MsoPath = string.Empty;
    }

    public static class OfficeInstaller
    {
        public static bool IsValidOfficeFolder(string? folder)
        {
            return !string.IsNullOrWhiteSpace(folder)
                && File.Exists(Path.Combine(folder!, "setup.exe"))
                && File.Exists(Path.Combine(folder!, "install.xml"));
        }

        /// <summary>The Office folder next to the exe, or the one given on the command line.</summary>
        public static string? FindOfficeFolder(string? given)
        {
            if (IsValidOfficeFolder(given))
            {
                return given;
            }

            string beside = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Office");
            return IsValidOfficeFolder(beside) ? beside : null;
        }

        public static string MissingFolderMessage()
        {
            string beside = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Office");
            return "مش لاقي مجلد Office. لازم يكون جنب البرنامج مجلد اسمه Office فيه setup.exe و install.xml. المكان اللي بدوّر فيه: " + beside;
        }

        public static InstallOutcome Install(string officeFolder, Action<string> progress, CancellationToken token)
        {
            InstallOutcome outcome = new InstallOutcome();

            if (!IsValidOfficeFolder(officeFolder))
            {
                outcome.Message = MissingFolderMessage();
                return outcome;
            }

            string setup = Path.Combine(officeFolder, "setup.exe");
            string config = Path.Combine(officeFolder, "install.xml");
            progress("بشغّل Office setup من " + officeFolder);

            try
            {
                ProcessStartInfo info = new ProcessStartInfo
                {
                    FileName = setup,
                    Arguments = "/config \"" + config + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = officeFolder
                };

                using (Process? process = Process.Start(info))
                {
                    if (process == null)
                    {
                        outcome.Message = "مقدرتش أشغّل setup.exe من " + officeFolder + ". اتأكد إن المجلد سليم.";
                        return outcome;
                    }

                    while (!process.HasExited)
                    {
                        token.ThrowIfCancellationRequested();
                        process.WaitForExit(500);
                    }

                    outcome.ExitCode = process.ExitCode;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                outcome.Message = "حصلت مشكلة وأنا بشغّل Office setup: " + ex.Message;
                return outcome;
            }

            progress("Office setup خلص بكود " + outcome.ExitCode + ".");

            if (outcome.ExitCode != 0 && outcome.ExitCode != 3010 && outcome.ExitCode != 1641)
            {
                outcome.Message = "Office setup رجع بكود " + outcome.ExitCode + "، فالتسطيب ما اتمش. جرّب تاني، ولو الكود اتكرر ابعتلي الصورة دي.";
                return outcome;
            }

            string? mso = WaitForMso(token);
            if (mso == null)
            {
                outcome.Message = "Office setup خلص، بس mso.dll لسه مش موجود في " + OfficeCheck.ExpectedMsoPath() + "، فالتسطيب ما اتمش.";
                return outcome;
            }

            outcome.Success = true;
            outcome.MsoPath = mso;
            outcome.Message = "التسطيب تم، و mso.dll موجود في " + mso;
            return outcome;
        }

        private static string? WaitForMso(CancellationToken token)
        {
            for (int attempt = 0; attempt < 15; attempt++)
            {
                token.ThrowIfCancellationRequested();
                string? path = OfficeCheck.MsoDllPath();
                if (path != null)
                {
                    return path;
                }

                Thread.Sleep(2000);
            }

            return null;
        }
    }
}
