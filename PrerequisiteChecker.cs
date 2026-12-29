using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Win32;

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

        public string Hint { get; set; } = string.Empty;
    }

    public sealed class PrerequisiteProbe
    {
        public bool Vb6Installed { get; set; }

        public bool AdoInstalled { get; set; }

        public bool OfficeInstalled { get; set; }

        public bool AceInstalled { get; set; }

        public bool CrystalInstalled { get; set; }

        public bool OfficeRequired { get; set; }

        public bool CrystalRequired { get; set; }

        public bool AceRequired { get; set; }
    }

    public static class PrerequisiteChecker
    {
        public static PrerequisiteProbe Probe(string? sourceFolder)
        {
            PrerequisiteProbe probe = new PrerequisiteProbe
            {
                Vb6Installed = FileExistsInSystem("msvbvm60.dll"),
                AdoInstalled = FileExistsInSystem("msado15.dll"),
                OfficeInstalled = MsoDllPath() != null,
                AceInstalled = KeyExistsInAnyView(@"SOFTWARE\Classes\Microsoft.ACE.OLEDB.12.0")
                    || KeyExistsInAnyView(@"SOFTWARE\Microsoft\Office\14.0\Access Connectivity Engine\Engines\ACE"),
                CrystalInstalled = FileExistsInSystem("craxdrt.dll") || CrystalKeyExists()
            };

            if (!string.IsNullOrWhiteSpace(sourceFolder) && Directory.Exists(sourceFolder))
            {
                probe.OfficeRequired = FolderNeedsOffice(sourceFolder);
                probe.CrystalRequired = FolderNeedsCrystal(sourceFolder);
                probe.AceRequired = FolderNeedsAce(sourceFolder);
            }

            return probe;
        }

        public static List<RequirementItem> BuildItems(PrerequisiteProbe probe, bool allowAutoInstall)
        {
            List<RequirementItem> items = new List<RequirementItem>();

            items.Add(new RequirementItem
            {
                Key = "vb6",
                Title = "VB6 Runtime",
                Detail = "msvbvm60.dll",
                State = probe.Vb6Installed ? RequirementState.Installed : RequirementState.Missing,
                Hint = probe.Vb6Installed
                    ? string.Empty
                    : "محتاج ملف vbrun60sp6.exe جنب السيتاب عشان يتسطّب بصامت."
            });

            items.Add(new RequirementItem
            {
                Key = "ado",
                Title = "ADO / MDAC",
                Detail = "msado15.dll",
                State = probe.AdoInstalled ? RequirementState.Installed : RequirementState.Missing,
                Hint = probe.AdoInstalled
                    ? string.Empty
                    : "محتاج حزمة MDAC 2.8 أو أداة MDAC_TYP.EXE جنب السيتاب."
            });

            items.Add(new RequirementItem
            {
                Key = "office",
                Title = "Office Shared Features (mso.dll)",
                Detail = "mso.dll",
                State = ResolveState(probe.OfficeRequired, probe.OfficeInstalled, allowAutoInstall),
                Hint = probe.OfficeRequired && !probe.OfficeInstalled
                    ? "هيتثبت بصامت من Office\\install.xml، ومحتاج مفتاح ترخيص على كل جهاز."
                    : string.Empty
            });

            items.Add(new RequirementItem
            {
                Key = "ace",
                Title = "Access Database Engine",
                Detail = "Microsoft.ACE.OLEDB.12.0",
                State = ResolveState(probe.AceRequired, probe.AceInstalled, false),
                Hint = probe.AceRequired && !probe.AceInstalled
                    ? "محتاج ملف AccessDatabaseEngine.exe جنب السيتاب."
                    : string.Empty
            });

            items.Add(new RequirementItem
            {
                Key = "crystal",
                Title = "Crystal Reports Runtime",
                Detail = "craxdrt.dll",
                State = ResolveState(probe.CrystalRequired, probe.CrystalInstalled, false),
                Hint = probe.CrystalRequired && !probe.CrystalInstalled
                    ? "محتاج CRRuntime_32bit.msi جنب السيتاب."
                    : string.Empty
            });

            return items;
        }

        private static RequirementState ResolveState(bool required, bool installed, bool allowAutoInstall)
        {
            if (!required)
            {
                return RequirementState.NotRequired;
            }

            if (installed)
            {
                return RequirementState.Installed;
            }

            return allowAutoInstall ? RequirementState.WillInstall : RequirementState.Missing;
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

        private static bool FileExistsInSystem(string fileName)
        {
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string[] candidates =
            {
                Path.Combine(windows, "SysWOW64", fileName),
                Path.Combine(windows, "System32", fileName)
            };

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool KeyExistsInAnyView(string subKey)
        {
            RegistryView[] views = { RegistryView.Registry64, RegistryView.Registry32 };
            foreach (RegistryView view in views)
            {
                try
                {
                    using RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                    using RegistryKey? key = baseKey.OpenSubKey(subKey);
                    if (key != null)
                    {
                        return true;
                    }
                }
                catch (Exception)
                {
                    // A view that is not available on this machine is not an error.
                }
            }

            return false;
        }

        private static bool CrystalKeyExists()
        {
            string[] keys =
            {
                @"SOFTWARE\SAP BusinessObjects\Crystal Reports for .NET Framework 4.0\4.0\Crystal Reports",
                @"SOFTWARE\Business Objects\Suite 12.0\Crystal Reports",
                @"SOFTWARE\Crystal Decisions\10.2\Crystal Reports"
            };

            foreach (string key in keys)
            {
                if (KeyExistsInAnyView(key))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool FolderNeedsOffice(string folder)
        {
            if (Directory.EnumerateFiles(folder, "mso*.dll", SearchOption.AllDirectories).Any())
            {
                return true;
            }

            return BinaryMentions(folder, new[] { "MSO.DLL", "CommandBars", "Office 14.0 Object Library" });
        }

        private static bool FolderNeedsCrystal(string folder)
        {
            string[] patterns = { "craxdrt.dll", "crpe32.dll", "*.rpt" };
            foreach (string pattern in patterns)
            {
                if (Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories).Any())
                {
                    return true;
                }
            }

            return BinaryMentions(folder, new[] { "CrystalDecisions", "CRAXDDRT", "Crystal Reports" });
        }

        private static bool FolderNeedsAce(string folder)
        {
            string[] patterns = { "*.accdb", "*.mdb" };
            foreach (string pattern in patterns)
            {
                if (Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories).Any())
                {
                    return true;
                }
            }

            return BinaryMentions(folder, new[] { "Microsoft.ACE.OLEDB.12.0", "Microsoft.Jet.OLEDB" });
        }

        private static bool BinaryMentions(string folder, string[] needles)
        {
            IEnumerable<string> binaries = Directory
                .EnumerateFiles(folder, "*.*", SearchOption.AllDirectories)
                .Where(path =>
                {
                    string extension = Path.GetExtension(path).ToLowerInvariant();
                    return extension == ".exe" || extension == ".dll" || extension == ".ocx";
                })
                .Take(40);

            foreach (string binary in binaries)
            {
                string text;
                try
                {
                    using FileStream stream = File.OpenRead(binary);
                    int length = (int)Math.Min(stream.Length, 4 * 1024 * 1024);
                    byte[] buffer = new byte[length];
                    int read = stream.Read(buffer, 0, length);
                    text = Encoding.ASCII.GetString(buffer, 0, read);
                }
                catch (Exception)
                {
                    continue;
                }

                foreach (string needle in needles)
                {
                    if (text.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
