using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace IcsDesktopSetup
{
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            App app = new App(Environment.GetCommandLineArgs());
            app.Run();
        }
    }

    public sealed class App : Application
    {
        private readonly string[] _args;
        private MainWindow _window = null!;
        private string? _screenshot;
        private string? _install;
        private double _delaySeconds;
        private bool _captureWhenDone;
        private bool _exitWhenDone;
        private bool _captured;

        public App(string[] args)
        {
            _args = args;
            DispatcherUnhandledException += OnUnhandled;
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                WriteLog("unhandled: " + e.ExceptionObject);
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            for (int i = 1; i < _args.Length; i++)
            {
                switch (_args[i])
                {
                    case "--screenshot":
                        _screenshot = Next(_args, ref i);
                        break;
                    case "--install":
                        _install = Next(_args, ref i);
                        break;
                    case "--screenshot-delay":
                        double.TryParse(Next(_args, ref i), out _delaySeconds);
                        break;
                    case "--capture-when-done":
                        _captureWhenDone = true;
                        break;
                    case "--exit-when-done":
                        _exitWhenDone = true;
                        break;
                }
            }

            _window = new MainWindow();
            _window.Show();

            if (!string.IsNullOrEmpty(_install))
            {
                _window.SetOfficeFolder(_install!);
                _window.RunFinished += OnRunFinished;
                _window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => _window.StartInstall(_install!)));
            }

            if (!string.IsNullOrEmpty(_screenshot))
            {
                if (_captureWhenDone)
                {
                    // captured from OnRunFinished
                }
                else if (_delaySeconds > 0)
                {
                    DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(_delaySeconds) };
                    timer.Tick += (s, ev) =>
                    {
                        timer.Stop();
                        CaptureAndStop();
                    };
                    timer.Start();
                }
                else
                {
                    _window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(CaptureAndStop));
                }
            }
        }

        private void OnRunFinished(bool success)
        {
            if (_exitWhenDone)
            {
                Environment.ExitCode = success ? 0 : 1;
            }

            if (!string.IsNullOrEmpty(_screenshot) && _captureWhenDone)
            {
                _window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(CaptureAndStop));
                return;
            }

            if (_exitWhenDone)
            {
                Shutdown(Environment.ExitCode);
            }
        }

        private void CaptureAndStop()
        {
            if (_captured)
            {
                return;
            }

            _captured = true;
            Capture();
            Shutdown(Environment.ExitCode);
        }

        private void Capture()
        {
            try
            {
                _window.UpdateLayout();
                FrameworkElement root = _window.Content as FrameworkElement ?? _window;
                int width = (int)Math.Ceiling(root.ActualWidth);
                int height = (int)Math.Ceiling(root.ActualHeight);
                if (width <= 0 || height <= 0)
                {
                    width = 780;
                    height = 420;
                }

                RenderTargetBitmap bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(root);

                PngBitmapEncoder encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));

                string path = Path.GetFullPath(_screenshot!);
                string? folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder))
                {
                    Directory.CreateDirectory(folder!);
                }

                using (FileStream stream = File.Create(path))
                {
                    encoder.Save(stream);
                }

                WriteLog("saved " + path + " " + width + "x" + height);
            }
            catch (Exception ex)
            {
                WriteLog("capture failed: " + ex);
            }
        }

        private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            WriteLog("unhandled: " + e.Exception);
            try
            {
                MessageBox.Show(
                    "حصلت مشكلة مش متوقعة: " + e.Exception.Message + "\n\nالبرنامج هيتقفل. جرّب تفتحه تاني.",
                    "ICS Desktop Setup",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception)
            {
                // Nothing left to do without a window.
            }

            Environment.ExitCode = 1;
            e.Handled = true;
            Shutdown(1);
        }

        private static void WriteLog(string line)
        {
            try
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "IcsDesktopSetup");
                Directory.CreateDirectory(folder);
                File.AppendAllText(Path.Combine(folder, "app.log"), DateTime.Now.ToString("s") + " " + line + Environment.NewLine);
            }
            catch (Exception)
            {
                // Logging must never be the reason the program fails.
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
