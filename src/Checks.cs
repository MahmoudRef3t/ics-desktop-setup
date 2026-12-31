using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace IcsDesktopSetup
{
    /// <summary>One row of the checklist: a check, its state, and the evidence it was decided on.</summary>
    public sealed class CheckResult
    {
        public string Key = string.Empty;
        public string Title = string.Empty;
        public string Evidence = string.Empty;
        public string Expected = string.Empty;
        public bool Installed;
        public bool EvidenceIsPath;
        public bool EvidenceExists;
    }

    public static class OfficeCheck
    {
        public const string ToolsKeyPath = @"SOFTWARE\Microsoft\Office\14.0\Common\InstallRoot";

        /// <summary>Test hooks: when set, the check reads these instead of the real machine.</summary>
        public static string? TestProgramFilesRoot;
        public static RegistryHive? TestHive;
        public static string? TestToolsKeyPath;

        public static List<CheckResult> Run()
        {
            List<CheckResult> list = new List<CheckResult>();

            string? mso = MsoDllPath();
            list.Add(new CheckResult
            {
                Key = "shared",
                Title = "Office Shared Features (mso.dll)",
                Installed = mso != null,
                Evidence = mso ?? ExpectedMsoPath(),
                Expected = ExpectedMsoPath(),
                EvidenceIsPath = true,
                EvidenceExists = mso != null
            });

            string toolsEvidence;
            string toolsFolder;
            bool tools = OfficeToolsInstalled(out toolsEvidence, out toolsFolder);
            list.Add(new CheckResult
            {
                Key = "tools",
                Title = "Office 2010 Tools",
                Installed = tools,
                Evidence = toolsEvidence,
                EvidenceIsPath = false,
                EvidenceExists = tools
            });

            return list;
        }

        public static string? MsoDllPath()
        {
            foreach (string root in ProgramFilesRoots())
            {
                string candidate = Path.Combine(root, "Common Files", "Microsoft Shared", "OFFICE14", "mso.dll");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        public static string ExpectedMsoPath()
        {
            List<string> roots = ProgramFilesRoots();
            string root = roots.Count > 0 ? roots[0] : @"C:\Program Files";
            return Path.Combine(root, "Common Files", "Microsoft Shared", "OFFICE14", "mso.dll");
        }

        public static bool OfficeToolsInstalled(out string evidence)
        {
            string folder;
            return OfficeToolsInstalled(out evidence, out folder);
        }

        public static bool OfficeToolsInstalled(out string evidence, out string folder)
        {
            RegistryHive hive = TestHive ?? RegistryHive.LocalMachine;
            string keyPath = TestToolsKeyPath ?? ToolsKeyPath;
            evidence = (hive == RegistryHive.CurrentUser ? "HKCU\\" : "HKLM\\") + keyPath;
            folder = string.Empty;

            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (RegistryKey baseKey = RegistryKey.OpenBaseKey(hive, view))
                    using (RegistryKey? key = baseKey.OpenSubKey(keyPath))
                    {
                        if (key != null)
                        {
                            string? path = key.GetValue("Path") as string;
                            folder = path ?? string.Empty;
                            return true;
                        }
                    }
                }
                catch (Exception)
                {
                    // A registry view that cannot be read is not a finding of its own.
                }
            }

            return false;
        }

        public static List<string> ProgramFilesRoots()
        {
            List<string> roots = new List<string>();

            if (!string.IsNullOrEmpty(TestProgramFilesRoot))
            {
                roots.Add(TestProgramFilesRoot!);
                return roots;
            }

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (!string.IsNullOrEmpty(programFiles))
            {
                roots.Add(programFiles);
            }

            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrEmpty(programFilesX86) && programFilesX86 != programFiles)
            {
                roots.Add(programFilesX86);
            }

            return roots;
        }
    }
}
