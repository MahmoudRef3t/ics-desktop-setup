using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace IcsDesktopSetup
{
    public partial class App : Application
    {
        public static string? DemoState { get; private set; }

        private void OnStartup(object sender, StartupEventArgs e)
        {
            string? screenshotPath = null;
            string? source = null;
            string? target = null;
            bool elevatedInstall = false;
            string? officeFolder = null;

            string[] args = e.Args;
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--screenshot":
                        screenshotPath = Next(args, ref i);
                        break;
                    case "--source":
                        source = Next(args, ref i);
                        break;
                    case "--target":
                        target = Next(args, ref i);
                        break;
                    case "--office":
                        officeFolder = Next(args, ref i);
                        break;
                    case "--elevated-install":
                        elevatedInstall = true;
                        break;
                    case "--demo-state":
                        DemoState = Next(args, ref i);
                        break;
                }
            }

            MainWindow window = new MainWindow();

            if (!string.IsNullOrWhiteSpace(officeFolder))
            {
                window.SetOfficeFolder(officeFolder);
            }

            if (!string.IsNullOrEmpty(screenshotPath))
            {
                window.PrepareScreenshot();
                window.Show();
                window.Dispatcher.BeginInvoke(
                    DispatcherPriority.ApplicationIdle,
                    new Action(() => Capture(window, screenshotPath!, source, target)));
                return;
            }

            window.Show();

            if (elevatedInstall)
            {
                window.StartInstallFromArguments();
            }
        }

        private static void Capture(MainWindow window, string path, string? source, string? target)
        {
            try
            {
                window.UpdateLayout();
                FrameworkElement root = window.Content as FrameworkElement ?? window;

                int width = (int)Math.Ceiling(root.ActualWidth);
                int height = (int)Math.Ceiling(root.ActualHeight);
                if (width <= 0 || height <= 0)
                {
                    width = 660;
                    height = 420;
                }

                RenderTargetBitmap bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(root);

                PngBitmapEncoder encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));

                string? folder = Path.GetDirectoryName(Path.GetFullPath(path));
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                using (FileStream stream = File.Create(path))
                {
                    encoder.Save(stream);
                }

                File.WriteAllLines(path + ".log", new[]
                {
                    "saved " + path,
                    "size " + width + "x" + height,
                    "state " + (DemoState ?? "live"),
                    "source " + (source ?? "-"),
                    "target " + (target ?? "-")
                });
            }
            catch (Exception ex)
            {
                try
                {
                    File.WriteAllLines(path + ".log", new[] { "ERROR " + ex });
                }
                catch (Exception)
                {
                    // Nothing else to do without a console.
                }
            }
            finally
            {
                window.Close();
                Current.Shutdown();
            }
        }

        private static string? Next(string[] args, ref int index)
        {
            if (index + 1 >= args.Length)
            {
                return null;
            }

            index++;
            return args[index];
        }
    }
}
