using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace IcsDesktopSetup
{
    public sealed class InstallOptions
    {
        public bool DesktopShortcut { get; set; } = true;

        public bool StartMenuShortcut { get; set; } = true;

        public bool RegisterComponents { get; set; } = true;

        public bool InstallMissingPrerequisites { get; set; } = true;

        public bool LaunchAfterInstall { get; set; }

        public bool PinToTaskbar { get; set; } = true;

        public string? OfficeFolderPath { get; set; }

        public string ToArgument()
        {
            return InstallOptionsText.ToArgument(this);
        }
    }

    public static class InstallOptionsText
    {
        public static string ToArgument(InstallOptions options)
        {
            List<string> parts = new List<string>();
            if (options.DesktopShortcut)
            {
                parts.Add("desktop");
            }

            if (options.StartMenuShortcut)
            {
                parts.Add("startmenu");
            }

            if (options.RegisterComponents)
            {
                parts.Add("register");
            }

            if (options.InstallMissingPrerequisites)
            {
                parts.Add("prereq");
            }

            if (options.LaunchAfterInstall)
            {
                parts.Add("launch");
            }

            if (options.PinToTaskbar)
            {
                parts.Add("pin");
            }

            return string.Join(",", parts.ToArray());
        }

        public static InstallOptions FromArgument(string? value)
        {
            InstallOptions options = new InstallOptions
            {
                DesktopShortcut = false,
                StartMenuShortcut = false,
                RegisterComponents = false,
                InstallMissingPrerequisites = false,
                LaunchAfterInstall = false,
                PinToTaskbar = false
            };

            if (string.IsNullOrWhiteSpace(value))
            {
                return options;
            }

            foreach (string raw in value!.Split(','))
            {
                switch (raw.Trim().ToLowerInvariant())
                {
                    case "desktop":
                        options.DesktopShortcut = true;
                        break;
                    case "startmenu":
                        options.StartMenuShortcut = true;
                        break;
                    case "register":
                        options.RegisterComponents = true;
                        break;
                    case "prereq":
                        options.InstallMissingPrerequisites = true;
                        break;
                    case "launch":
                        options.LaunchAfterInstall = true;
                        break;
                    case "pin":
                        options.PinToTaskbar = true;
                        break;
                }
            }

            return options;
        }
    }

    public sealed class InstallResult
    {
        public bool Success { get; set; }

        public int FilesCopied { get; set; }

        public int ComponentsRegistered { get; set; }

        public int ComponentsFailed { get; set; }

        public List<string> Warnings { get; } = new List<string>();
    }

    public static class InstallEngine
    {
        public static Task<InstallResult> RunAsync(
            string sourceFolder,
            string targetFolder,
            InstallOptions options,
            IReadOnlyList<RequirementItem> requirements,
            IProgress<string> log,
            IProgress<int> progress,
            CancellationToken token)
        {
            return Task.Run(
                () => Run(sourceFolder, targetFolder, options, requirements, log, progress, token),
                token);
        }

        private static InstallResult Run(
            string sourceFolder,
            string targetFolder,
            InstallOptions options,
            IReadOnlyList<RequirementItem> requirements,
            IProgress<string> log,
            IProgress<int> progress,
            CancellationToken token)
        {
            InstallResult result = new InstallResult();

            log.Report("المصدر: " + sourceFolder);
            log.Report("مكان التثبيت: " + targetFolder);
            progress.Report(2);

            if (!Directory.Exists(sourceFolder))
            {
                throw new DirectoryNotFoundException("مجلد البرنامج مش موجود: " + sourceFolder);
            }

            string[] files = Directory.GetFiles(sourceFolder, "*", SearchOption.AllDirectories);
            if (files.Length == 0)
            {
                throw new InvalidOperationException("مجلد البرنامج فاضي، مفيش ملفات تنسخ.");
            }

            token.ThrowIfCancellationRequested();
            CopyFiles(sourceFolder, targetFolder, files, result, log, progress, token);

            token.ThrowIfCancellationRequested();
            RegisterComponents(targetFolder, options, result, log, progress, token);

            token.ThrowIfCancellationRequested();
            if (!InstallPrerequisites(requirements, options, result, log, progress, token))
            {
                result.Success = false;
                log.Report("التثبيت وقف قبل ما يخلص.");
                return result;
            }

            token.ThrowIfCancellationRequested();
            CreateShortcuts(targetFolder, options, result, log, progress, token);

            token.ThrowIfCancellationRequested();
            progress.Report(98);
            LaunchApplication(targetFolder, options, result, log);

            progress.Report(100);
            result.Success = true;
            return result;
        }

        private static void CopyFiles(
            string sourceFolder,
            string targetFolder,
            string[] files,
            InstallResult result,
            IProgress<string> log,
            IProgress<int> progress,
            CancellationToken token)
        {
            log.Report("نسخ الملفات...");
            if (!Directory.Exists(targetFolder))
            {
                Directory.CreateDirectory(targetFolder);
            }

            int copied = 0;
            foreach (string file in files)
            {
                token.ThrowIfCancellationRequested();
                string relative = Path.GetRelativePath(sourceFolder, file);
                string destination = Path.Combine(targetFolder, relative);

                string? directory = Path.GetDirectoryName(destination);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.Copy(file, destination, true);
                copied++;

                int percent = 5 + (int)(40.0 * copied / files.Length);
                progress.Report(percent);
            }

            result.FilesCopied = copied;
            log.Report("اتنسخ " + copied.ToString() + " ملف.");
        }

        private static void RegisterComponents(
            string targetFolder,
            InstallOptions options,
            InstallResult result,
            IProgress<string> log,
            IProgress<int> progress,
            CancellationToken token)
        {
            if (!options.RegisterComponents)
            {
                log.Report("تسجيل المكونات متوقف من الخيارات، تم تخطيه.");
                progress.Report(60);
                return;
            }

            string[] components = Directory
                .GetFiles(targetFolder, "*.*", SearchOption.AllDirectories)
                .Where(path =>
                    path.EndsWith(".ocx", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path)
                .ToArray();

            if (components.Length == 0)
            {
                log.Report("مفيش OCX أو DLL في مجلد البرنامج، مش محتاج تسجيل.");
                progress.Report(60);
                return;
            }

            string regsvr32 = ResolveRegsvr32();
            log.Report("تسجيل " + components.Length.ToString() + " مكون بـ regsvr32 (32-bit)...");

            int done = 0;
            foreach (string component in components)
            {
                token.ThrowIfCancellationRequested();
                string fileName = Path.GetFileName(component);

                try
                {
                    ProcessStartInfo startInfo = new ProcessStartInfo
                    {
                        FileName = regsvr32,
                        Arguments = "/s \"" + component + "\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };

                    using Process? process = Process.Start(startInfo);
                    if (process != null)
                    {
                        process.WaitForExit(60000);
                        if (process.HasExited && process.ExitCode == 0)
                        {
                            result.ComponentsRegistered++;
                            log.Report("تم تسجيل " + fileName + ".");
                        }
                        else
                        {
                            result.ComponentsFailed++;
                            string warning = "فشل تسجيل " + fileName + " (كود " + (process.HasExited ? process.ExitCode : -1).ToString() + ").";
                            result.Warnings.Add(warning);
                            log.Report(warning);
                        }
                    }
                }
                catch (Exception ex)
                {
                    result.ComponentsFailed++;
                    string warning = "خطأ في تسجيل " + fileName + ": " + ex.Message;
                    result.Warnings.Add(warning);
                    log.Report(warning);
                }

                done++;
                progress.Report(45 + (int)(15.0 * done / components.Length));
            }

            log.Report("تم تسجيل " + result.ComponentsRegistered.ToString() + " مكون، وفشل " + result.ComponentsFailed.ToString() + ".");
        }

        private static string ResolveRegsvr32()
        {
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string sysWow64 = Path.Combine(windows, "SysWOW64", "regsvr32.exe");
            if (File.Exists(sysWow64))
            {
                return sysWow64;
            }

            return Path.Combine(windows, "System32", "regsvr32.exe");
        }

        private static bool InstallPrerequisites(
            IReadOnlyList<RequirementItem> requirements,
            InstallOptions options,
            InstallResult result,
            IProgress<string> log,
            IProgress<int> progress,
            CancellationToken token)
        {
            List<RequirementItem> pending = requirements
                .Where(item => item.State == RequirementState.WillInstall)
                .ToList();

            if (pending.Count == 0)
            {
                log.Report("مفيش متطلبات محتاجة تثبيت.");
                progress.Report(75);
                return true;
            }

            if (!options.InstallMissingPrerequisites)
            {
                log.Report("تثبيت المتطلبات متوقف من الخيارات، تم تخطيه.");
                progress.Report(75);
                return true;
            }

            int index = 0;
            foreach (RequirementItem item in pending)
            {
                token.ThrowIfCancellationRequested();
                if (item.Key == "office")
                {
                    if (!InstallOffice(options, result, log, token))
                    {
                        return false;
                    }
                }
                else if (item.Key == "vb6")
                {
                    RunFolderInstaller("VB6", new[] { "vbrun60sp6.exe", "vbrun60.exe", "*.exe" }, "/q", item.Title, log, token);
                }
                else if (item.Key == "ace")
                {
                    RunFolderInstaller("ACE", new[] { "AccessDatabaseEngine.exe", "*.exe" }, "/quiet", item.Title, log, token);
                }
                else if (item.Key == "crystal")
                {
                    RunFolderInstaller("Crystal", new[] { "*.msi", "*.exe" }, "/qn", item.Title, log, token);
                }

                index++;
                progress.Report(60 + (int)(15.0 * index / pending.Count));
            }

            return true;
        }

        private static void RunFolderInstaller(
            string folderName,
            string[] patterns,
            string arguments,
            string title,
            IProgress<string> log,
            CancellationToken token)
        {
            string folder = Path.Combine(AppContext.BaseDirectory, folderName);
            string? installer = null;

            if (Directory.Exists(folder))
            {
                foreach (string pattern in patterns)
                {
                    installer = Directory
                        .EnumerateFiles(folder, pattern, SearchOption.TopDirectoryOnly)
                        .OrderBy(path => path)
                        .FirstOrDefault();

                    if (!string.IsNullOrEmpty(installer))
                    {
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(installer))
            {
                log.Report("مفيش ملف تثبيت في مجلد " + folderName + "، تم تخطي " + title + ".");
                return;
            }

            token.ThrowIfCancellationRequested();
            log.Report("تثبيت " + title + " من " + Path.GetFileName(installer) + "...");

            try
            {
                ProcessStartInfo startInfo;
                if (installer!.EndsWith(".msi", StringComparison.OrdinalIgnoreCase))
                {
                    startInfo = new ProcessStartInfo
                    {
                        FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "msiexec.exe"),
                        Arguments = "/i \"" + installer + "\" " + arguments,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                }
                else
                {
                    startInfo = new ProcessStartInfo
                    {
                        FileName = installer,
                        Arguments = arguments,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WorkingDirectory = folder
                    };
                }

                using Process? process = Process.Start(startInfo);
                if (process != null)
                {
                    process.WaitForExit();
                    if (process.HasExited && (process.ExitCode == 0 || process.ExitCode == 3010 || process.ExitCode == 1641))
                    {
                        log.Report("تم تثبيت " + title + ".");
                    }
                    else
                    {
                        log.Report("تثبيت " + title + " رجع بكود " + (process.HasExited ? process.ExitCode : -1).ToString() + ".");
                    }
                }
            }
            catch (Exception ex)
            {
                log.Report("فشل تثبيت " + title + ": " + ex.Message);
            }
        }

        private static bool InstallOffice(InstallOptions options, InstallResult result, IProgress<string> log, CancellationToken token)
        {
            string officeFolder = string.IsNullOrWhiteSpace(options.OfficeFolderPath)
                ? Path.Combine(AppContext.BaseDirectory, "Office")
                : options.OfficeFolderPath!;

            string? setup = File.Exists(Path.Combine(officeFolder, "setup.exe"))
                ? Path.Combine(officeFolder, "setup.exe")
                : null;
            if (string.IsNullOrEmpty(setup))
            {
                string warning = "مفيش Office setup.exe في " + officeFolder + "، ومش هينفع أثبت Office Shared Features، فالتثبيت وقف.";
                result.Warnings.Add(warning);
                log.Report(warning);
                return false;
            }

            string config = Path.Combine(officeFolder, "install.xml");
            if (!File.Exists(config))
            {
                string warning = "ملف Office\\install.xml مش موجود جنب السيتاب، فالتثبيت وقف.";
                result.Warnings.Add(warning);
                log.Report(warning);
                return false;
            }

            log.Report("تثبيت Office 2010 Shared Features + Tools بصامت...");
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = setup!,
                    Arguments = "/config \"" + config + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(setup!) ?? officeFolder
                };

                using Process? process = Process.Start(startInfo);
                if (process == null)
                {
                    throw new InvalidOperationException("مقدرتش أشغّل Office setup.exe.");
                }

                process.WaitForExit();
                token.ThrowIfCancellationRequested();

                if (process.ExitCode == 0 || process.ExitCode == 3010)
                {
                    log.Report("Office setup خلص (كود " + process.ExitCode.ToString() + ").");
                }
                else
                {
                    string warning = "Office setup رجع بكود " + process.ExitCode.ToString() + "، فالتثبيت وقف. راجع اللوج بتاعه.";
                    result.Warnings.Add(warning);
                    log.Report(warning);
                    return false;
                }
            }
            catch (Exception ex)
            {
                string warning = "فشل تثبيت Office: " + ex.Message;
                result.Warnings.Add(warning);
                log.Report(warning);
                return false;
            }

            return VerifyMsoDll(result, log, token);
        }

        private static bool VerifyMsoDll(InstallResult result, IProgress<string> log, CancellationToken token)
        {
            for (int attempt = 0; attempt < 15; attempt++)
            {
                token.ThrowIfCancellationRequested();

                if (PrerequisiteChecker.MsoDllPath() != null)
                {
                    log.Report("اتأكدت إن mso.dll موجود بعد التثبيت.");
                    return true;
                }

                System.Threading.Thread.Sleep(2000);
            }

            string failure = "Office setup خلص بس mso.dll مش موجود في " + PrerequisiteChecker.MsoDllExpectedPath() +
                             "، فالتثبيت وقف. راجع إن الـconfig سطّب Office Shared Features.";
            result.Warnings.Add(failure);
            log.Report(failure);
            return false;
        }

        private static void CreateShortcuts(
            string targetFolder,
            InstallOptions options,
            InstallResult result,
            IProgress<string> log,
            IProgress<int> progress,
            CancellationToken token)
        {
            string? executable = Directory
                .GetFiles(targetFolder, "*.exe", SearchOption.AllDirectories)
                .OrderByDescending(path => new FileInfo(path).Length)
                .FirstOrDefault();

            if (string.IsNullOrEmpty(executable))
            {
                log.Report("مفيش EXE في مكان التثبيت، الشورت كتات اتخطت.");
                progress.Report(95);
                return;
            }

            string name = Path.GetFileNameWithoutExtension(executable);

            if (options.DesktopShortcut)
            {
                token.ThrowIfCancellationRequested();
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desktop, name + ".lnk"), executable!, targetFolder, name);
                log.Report("شورت كت على الديسكتوب.");
                progress.Report(88);
            }

            if (options.StartMenuShortcut)
            {
                token.ThrowIfCancellationRequested();
                string startMenu = Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms);
                CreateShortcut(Path.Combine(startMenu, name + ".lnk"), executable!, targetFolder, name);
                log.Report("شورت كت في Start Menu.");
                progress.Report(91);
            }

            if (options.PinToTaskbar)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    string pinned = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "Microsoft",
                        "Internet Explorer",
                        "Quick Launch",
                        "User Pinned",
                        "TaskBar");

                    Directory.CreateDirectory(pinned);
                    CreateShortcut(Path.Combine(pinned, name + ".lnk"), executable!, targetFolder, name);
                    log.Report("حاولت أثبّت البرنامج في شريط المهام (الويندوز ممكن يتجاهلها).");
                }
                catch (Exception ex)
                {
                    log.Report("تثبيت شريط المهام مش مدعوم على الويندوز ده: " + ex.Message);
                }

                progress.Report(94);
            }

            progress.Report(95);
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDirectory, string description)
        {
            Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                return;
            }

            object? shell = Activator.CreateInstance(shellType);
            if (shell == null)
            {
                return;
            }

            try
            {
                object? shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    System.Reflection.BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { shortcutPath });

                if (shortcut == null)
                {
                    return;
                }

                Type shortcutType = shortcut.GetType();
                shortcutType.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                shortcutType.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { workingDirectory });
                shortcutType.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { description });
                shortcutType.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { targetPath + ",0" });
                shortcutType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally
            {
                if (System.Runtime.InteropServices.Marshal.IsComObject(shell))
                {
                    System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);
                }
            }
        }

        private static void LaunchApplication(
            string targetFolder,
            InstallOptions options,
            InstallResult result,
            IProgress<string> log)
        {
            if (!options.LaunchAfterInstall)
            {
                return;
            }

            string? executable = Directory
                .GetFiles(targetFolder, "*.exe", SearchOption.AllDirectories)
                .OrderByDescending(path => new FileInfo(path).Length)
                .FirstOrDefault();

            if (string.IsNullOrEmpty(executable))
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = executable!,
                    WorkingDirectory = targetFolder,
                    UseShellExecute = true
                });
                log.Report("اتفتح البرنامج بعد التثبيت.");
            }
            catch (Exception ex)
            {
                string warning = "مقدرتش أفتح البرنامج: " + ex.Message;
                result.Warnings.Add(warning);
                log.Report(warning);
            }
        }
    }
}
