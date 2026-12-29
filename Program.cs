using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace IcsDesktopSetup
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string? screenshotPath = ReadArgument(args, "--screenshot");
            if (!string.IsNullOrEmpty(screenshotPath))
            {
                CaptureScreenshot(screenshotPath!, ReadArgument(args, "--source"), ReadArgument(args, "--target"));
                return;
            }

            if (!IsElevated())
            {
                DialogResult answer = MessageBox.Show(
                    "البرنامج محتاج صلاحيات مسؤول (Administrator) عشان ينسخ الملفات في Program Files ويسجّل مكونات النظام.\n\nتحب أعيد تشغيله كمسؤول؟",
                    "ICS Desktop Setup",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button1,
                    MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);

                if (answer == DialogResult.Yes)
                {
                    RestartElevated();
                }

                return;
            }

            Application.Run(new MainForm());
        }

        private static bool IsElevated()
        {
            try
            {
                using WindowsIdentity identity = WindowsIdentity.GetCurrent();
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void RestartElevated()
        {
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = Application.ExecutablePath,
                    UseShellExecute = true,
                    Verb = "runas"
                };

                Process.Start(startInfo);
            }
            catch (Exception)
            {
                MessageBox.Show(
                    "مقدرتش أعيد التشغيل بصلاحيات مسؤول. اقفل البرنامج وافتحه بـ Run as administrator.",
                    "ICS Desktop Setup",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error,
                    MessageBoxDefaultButton.Button1,
                    MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
            }
        }

        private static void CaptureScreenshot(string path, string? source, string? target)
        {
            string logPath = path + ".log";
            List<string> trace = new List<string>();
            try
            {
                trace.Add("start");
                using MainForm form = new MainForm();
                trace.Add("form created");
                form.ApplyStartupPaths(source, target);
                trace.Add("paths applied");
                form.Show();
                trace.Add("shown " + form.Width.ToString() + "x" + form.Height.ToString());
                form.Activate();

                for (int i = 0; i < 40; i++)
                {
                    Application.DoEvents();
                    Thread.Sleep(50);
                }

                trace.Add("messages pumped");
                using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
                    trace.Add("drawn");
                    string? folder = Path.GetDirectoryName(Path.GetFullPath(path));
                    if (!string.IsNullOrEmpty(folder))
                    {
                        Directory.CreateDirectory(folder);
                    }

                    bitmap.Save(path, ImageFormat.Png);
                    trace.Add("saved " + new FileInfo(path).Length.ToString() + " bytes");
                }

                form.Close();
            }
            catch (Exception ex)
            {
                trace.Add("ERROR " + ex.ToString());
                Environment.ExitCode = 1;
            }
            finally
            {
                try
                {
                    File.WriteAllLines(logPath, trace.ToArray());
                }
                catch (Exception)
                {
                    // Nothing else we can do without a console.
                }
            }
        }

        private static string? ReadArgument(string[] args, string name)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (!string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                System.Text.StringBuilder value = new System.Text.StringBuilder();
                for (int j = i + 1; j < args.Length; j++)
                {
                    if (args[j].StartsWith("--", StringComparison.Ordinal))
                    {
                        break;
                    }

                    if (value.Length > 0)
                    {
                        value.Append(' ');
                    }

                    value.Append(args[j]);
                }

                return value.ToString();
            }

            return null;
        }
    }
}
