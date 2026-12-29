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

            bool elevatedInstall = HasFlag(args, "--elevated-install");
            string? source = ReadArgument(args, "--source");
            string? target = ReadArgument(args, "--target");
            string? options = ReadArgument(args, "--options");

            using MainForm form = new MainForm();

            if (!string.IsNullOrWhiteSpace(source) || !string.IsNullOrWhiteSpace(target))
            {
                form.ApplyStartupPaths(source, target);
            }

            string? officeFolder = ReadArgument(args, "--office");
            if (!string.IsNullOrWhiteSpace(officeFolder))
            {
                form.SetOfficeFolder(officeFolder);
            }

            if (!string.IsNullOrWhiteSpace(options))
            {
                form.ApplyOptions(InstallOptionsText.FromArgument(options));
            }

            if (elevatedInstall)
            {
                form.Shown += (sender, eventArgs) => form.StartInstallFromArguments();
            }

            Application.Run(form);
        }

        private static bool HasFlag(string[] args, string name)
        {
            foreach (string arg in args)
            {
                if (string.Equals(arg, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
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
