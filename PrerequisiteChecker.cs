using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace IcsDesktopSetup
{
    public enum RequirementState
    {
        Installed,
        Missing,
        WillInstall,
        NotRequired
    }

    public sealed class RequirementItem
    {
        public string Key { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Detail { get; set; } = string.Empty;

        public RequirementState State { get; set; }
    }

    public sealed class PrerequisiteProbe
    {
        public bool OfficeInstalled { get; set; }

        public bool OfficeFolder { get; set; }

        public string? OfficeCustomFolder { get; set; }
    }

    public static class PrerequisiteChecker
    {
        public static PrerequisiteProbe Probe()
        {
            PrerequisiteProbe probe = new PrerequisiteProbe
            {
                OfficeInstalled = MsoDllPath() != null,
                OfficeFolder = FolderHasInstaller(AppContext.BaseDirectory, "Office")
            };

            return probe;
        }

        public static List<RequirementItem> BuildItems(PrerequisiteProbe probe, bool allowAutoInstall)
        {
            List<RequirementItem> items = new List<RequirementItem>();

            items.Add(new RequirementItem
            {
                Key = "office",
                Title = "Office Shared Features (mso.dll)",
                Detail = probe.OfficeInstalled
                    ? "mso.dll"
                    : (string.IsNullOrWhiteSpace(probe.OfficeCustomFolder) ? MissingHint("Office") : probe.OfficeCustomFolder!),
                State = ResolveState(probe.OfficeInstalled, probe.OfficeFolder, allowAutoInstall)
            });

            return items;
        }

        public static string? MsoDllPath()
        {
            List<string> roots = new List<string>();

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (!string.IsNullOrEmpty(programFiles))
            {
                roots.Add(Path.Combine(programFiles, "Common Files"));
            }

            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrEmpty(programFilesX86))
            {
                roots.Add(Path.Combine(programFilesX86, "Common Files"));
            }

            foreach (string root in roots)
            {
                string candidate = Path.Combine(root, "Microsoft Shared", "OFFICE14", "mso.dll");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        public static string MsoDllExpectedPath()
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return Path.Combine(programFiles, "Common Files", "Microsoft Shared", "OFFICE14", "mso.dll");
        }

        private static RequirementState ResolveState(bool installed, bool folderPresent, bool allowAutoInstall)
        {
            if (installed)
            {
                return RequirementState.Installed;
            }

            if (folderPresent && allowAutoInstall)
            {
                return RequirementState.WillInstall;
            }

            return RequirementState.Missing;
        }

        private static string MissingHint(string folderName)
        {
            return "حط مجلد " + folderName + " جنب البرنامج.";
        }

        private static bool FolderHasInstaller(string baseFolder, string folderName)
        {
            try
            {
                string folder = Path.Combine(baseFolder, folderName);
                if (!Directory.Exists(folder))
                {
                    return false;
                }

                return Directory.EnumerateFiles(folder, "*", SearchOption.TopDirectoryOnly).Any();
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
