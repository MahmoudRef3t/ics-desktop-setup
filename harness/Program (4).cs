using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using IcsDesktopSetup;
using Microsoft.Win32;

namespace Harness
{
    /// <summary>
    /// Tests the check and install logic on a real Windows machine without needing Office:
    /// the Office folder is a stand-in exe and the "machine" is a temp folder plus a test registry key.
    /// </summary>
    internal static class Program
    {
        private static int _failures;
        private static string _root = string.Empty;
        private static string _fakeSetup = string.Empty;

        private static int Main(string[] args)
        {
            _root = Path.Combine(Path.GetTempPath(), "ics-setup-tests-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(_root);

            string? given = args.Length > 0 ? args[0] : null;
            _fakeSetup = given != null && File.Exists(given)
                ? given
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FakeSetup.exe");

            Console.WriteLine("harness root: " + _root);
            Console.WriteLine("fake setup:  " + _fakeSetup);

            OfficeCheck.TestProgramFilesRoot = Path.Combine(_root, "ProgramFiles");
            OfficeCheck.TestHive = RegistryHive.CurrentUser;
            OfficeCheck.TestToolsKeyPath = @"Software\IcsDesktopSetupTests\Office14";

            Run("clean machine: both missing", CleanMachineMissing);
            Run("mso.dll found when the file exists", MsoFound);
            Run("registry key found when it exists", ToolsFound);
            Run("missing Office folder is a plain failure", MissingFolder);
            Run("a folder without setup.exe is refused", FolderWithoutSetup);
            Run("setup exits 0 but mso.dll never appears: not installed", SetupLies);
            Run("setup exits 3: reported with its code", SetupFails);
            Run("setup installs: mso.dll is verified", SetupWorks);

            Console.WriteLine(_failures == 0 ? "ALL TESTS PASSED" : _failures + " TEST(S) FAILED");
            try
            {
                Directory.Delete(_root, true);
            }
            catch (Exception)
            {
                // temp leftovers are harmless
            }

            return _failures == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS  " + name);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.WriteLine("FAIL  " + name + " :: " + ex.Message);
            }
        }

        private static void CleanMachine()
        {
            try
            {
                string mso = Path.Combine(OfficeCheck.TestProgramFilesRoot!, "Common Files", "Microsoft Shared", "OFFICE14", "mso.dll");
                if (File.Exists(mso))
                {
                    File.Delete(mso);
                }
            }
            catch (Exception)
            {
                // nothing to clean
            }

            try
            {
                using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64))
                {
                    baseKey.DeleteSubKeyTree(OfficeCheck.TestToolsKeyPath!, false);
                }
            }
            catch (Exception)
            {
                // nothing to clean
            }
        }

        private static void CleanMachineMissing()
        {
            CleanMachine();
            List<CheckResult> results = OfficeCheck.Run();
            Assert(results.Count == 2, "expected two checks, got " + results.Count);
            Assert(!results[0].Installed, "mso.dll should be missing");
            Assert(!results[1].Installed, "the Office 2010 Tools key should be missing");
            Assert(results[0].Evidence.Length > 0 && results[1].Evidence.Length > 0, "every row must carry evidence");
        }

        private static void MsoFound()
        {
            CleanMachine();
            string folder = Path.Combine(OfficeCheck.TestProgramFilesRoot!, "Common Files", "Microsoft Shared", "OFFICE14");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "mso.dll"), "fake");

            List<CheckResult> results = OfficeCheck.Run();
            Assert(results[0].Installed, "mso.dll should be found");
            Assert(results[0].EvidenceIsPath, "mso.dll evidence is a path");
            Assert(results[0].EvidenceExists, "mso.dll evidence exists");
        }

        private static void ToolsFound()
        {
            CleanMachine();
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(OfficeCheck.TestToolsKeyPath!))
            {
                key.SetValue("Path", @"C:\Program Files\Microsoft Office\Office14\");
            }

            List<CheckResult> results = OfficeCheck.Run();
            Assert(results[1].Installed, "the Office 2010 Tools key should be found");
            Assert(results[1].Evidence.StartsWith("HKCU"), "the evidence line names the key");
        }

        private static void MissingFolder()
        {
            InstallOutcome outcome = OfficeInstaller.Install(Path.Combine(_root, "nope"), line => { }, CancellationToken.None);
            Assert(!outcome.Success, "a missing folder must not report success");
            Assert(outcome.Message.Contains("Office"), "the message says what is wrong");
        }

        private static void FolderWithoutSetup()
        {
            string folder = NewFolder("half");
            File.WriteAllText(Path.Combine(folder, "install.xml"), "<Configuration/>");
            InstallOutcome outcome = OfficeInstaller.Install(folder, line => { }, CancellationToken.None);
            Assert(!outcome.Success, "a folder without setup.exe must not report success");
        }

        private static void SetupLies()
        {
            CleanMachine();
            string folder = NewFolder("lie");
            InstallOutcome outcome = OfficeInstaller.Install(folder, line => { }, CancellationToken.None);
            Assert(!outcome.Success, "exit 0 without mso.dll must not report success");
            Assert(outcome.Message.Contains("mso.dll"), "the message names mso.dll: " + outcome.Message);
            Assert(OfficeCheck.MsoDllPath() == null, "mso.dll is still missing");
        }

        private static void SetupFails()
        {
            CleanMachine();
            string folder = NewFolder("fail");
            InstallOutcome outcome = OfficeInstaller.Install(folder, line => { }, CancellationToken.None);
            Assert(!outcome.Success, "a non-zero exit must not report success");
            Assert(outcome.Message.Contains("3"), "the message carries the exit code: " + outcome.Message);
        }

        private static void SetupWorks()
        {
            CleanMachine();
            string folder = NewFolder("ok");
            InstallOutcome outcome = OfficeInstaller.Install(folder, line => { }, CancellationToken.None);
            Assert(outcome.Success, "a real install must report success: " + outcome.Message);
            Assert(OfficeCheck.MsoDllPath() != null, "mso.dll must exist after a successful install");

            List<CheckResult> results = OfficeCheck.Run();
            Assert(results[0].Installed, "the checklist must show Office Shared Features installed");
            Assert(results[1].Installed, "the checklist must show Office 2010 Tools installed");
        }

        private static string NewFolder(string mode)
        {
            string folder = Path.Combine(_root, "office-" + mode);
            Directory.CreateDirectory(folder);
            File.Copy(_fakeSetup, Path.Combine(folder, "setup.exe"), true);
            File.WriteAllText(Path.Combine(folder, "install.xml"), "<Configuration Product=\"ProPlus\"><OptionState Id=\"OfficeShared\" State=\"Local\"/></Configuration>");
            Environment.SetEnvironmentVariable("FAKESETUP_MODE", mode);
            Environment.SetEnvironmentVariable("FAKESETUP_ROOT", OfficeCheck.TestProgramFilesRoot);
            Environment.SetEnvironmentVariable("FAKESETUP_REGKEY", OfficeCheck.TestToolsKeyPath);
            return folder;
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }
    }
}
