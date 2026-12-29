using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace IcsDesktopSetup
{
    public sealed class CheckResult
    {
        public string Key { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Evidence { get; set; } = string.Empty;

        public bool Installed { get; set; }

        public string Path { get; set; } = string.Empty;
    }

    public static class OfficeCheck
    {
        public const string OfficeToolsKey = @"SOFTWARE\Microsoft\Office\14.0\Common\InstallRoot";

        public static List<CheckResult> Run()
        {
            List<CheckResult> results = new List<CheckResult>();

            string? msoPath = MsoDllPath();
            results.Add(new CheckResult
            {
                Key = "office-shared",
                Title = "Office Shared Features (mso.dll)",
                Installed = msoPath != null,
                Path = msoPath ?? MsoDllExpectedPath(),
                Evidence = msoPath ?? ("مش موجود في " + MsoDllExpectedPath())
            });

            string toolsEvidence;
            string toolsFolder;
            bool toolsInstalled = OfficeToolsInstalled(out toolsEvidence, out toolsFolder);
            results.Add(new CheckResult
            {
                Key = "office-tools",
                Title = "Office 2010 Tools",
                Installed = toolsInstalled,
                Path = toolsFolder,
                Evidence = toolsEvidence
            });

            return results;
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

        public static string MsoDllExpectedPath()
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            return Path.Combine(programFiles, "Common Files", "Microsoft Shared", "OFFICE14", "mso.dll");
        }

        public static bool OfficeToolsInstalled(out string evidence)
        {
            return OfficeToolsInstalled(out evidence, out _);
        }

        public static bool OfficeToolsInstalled(out string evidence, out string folder)
        {
            foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                    using RegistryKey? key = baseKey.OpenSubKey(OfficeToolsKey);
                    if (key != null)
                    {
                        string? path = key.GetValue("Path") as string;
                        folder = path ?? string.Empty;
                        evidence = "HKLM\\" + OfficeToolsKey + (string.IsNullOrWhiteSpace(path) ? string.Empty : " = " + path);
                        return true;
                    }
                }
                catch (Exception)
                {
                    // A registry view that is not available is not a finding.
                }
            }

            folder = string.Empty;
            evidence = "مفيش مفتاح HKLM\\" + OfficeToolsKey;
            return false;
        }

        private static IEnumerable<string> ProgramFilesRoots()
        {
            List<string> roots = new List<string>();

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (!string.IsNullOrEmpty(programFiles))
            {
                roots.Add(programFiles);
            }

            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrEmpty(programFilesX86))
            {
                roots.Add(programFilesX86);
            }

            return roots;
        }
    }
}
