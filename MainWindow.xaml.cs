using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace IcsDesktopSetup
{
    public partial class MainWindow : Window
    {
        private static readonly Brush AmberBack = NewBrush("#FEF3C7");
        private static readonly Brush AmberDot = NewBrush("#D97706");
        private static readonly Brush AmberText = NewBrush("#B45309");
        private static readonly Brush GreenBack = NewBrush("#DCFCE7");
        private static readonly Brush GreenDot = NewBrush("#16A34A");
        private static readonly Brush GreenText = NewBrush("#15803D");
        private static readonly Brush BlueBack = NewBrush("#EEF2FF");
        private static readonly Brush BlueDot = NewBrush("#4F46E5");
        private static readonly Brush BlueText = NewBrush("#4338CA");
        private static readonly Brush GreyBack = NewBrush("#F1F5F9");
        private static readonly Brush GreyDot = NewBrush("#94A3B8");
        private static readonly Brush GreyText = NewBrush("#64748B");

        private List<CheckResult> _results = new List<CheckResult>();
        private string? _officeFolder;
        private bool _installing;
        private bool _checking;
        private Storyboard? _pulse;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private static Brush NewBrush(string hex)
        {
            SolidColorBrush brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (App.DemoState != null)
            {
                ApplyDemoState(App.DemoState);
                return;
            }

            RefreshChecks();
        }

        public void PrepareScreenshot()
        {
            // Nothing to do: Loaded applies the demo state when one was requested.
        }

        public void SetOfficeFolder(string? folder)
        {
            if (!string.IsNullOrWhiteSpace(folder))
            {
                _officeFolder = folder;
            }
        }

        public async void StartInstallFromArguments()
        {
            await RunInstallAsync();
        }

        private void ApplyDemoState(string state)
        {
            bool installed = string.Equals(state, "installed", StringComparison.OrdinalIgnoreCase);
            _results = new List<CheckResult>
            {
                new CheckResult
                {
                    Title = "Office Shared Features",
                    Installed = installed,
                    Path = @"C:\Program Files (x86)\Common Files\Microsoft Shared\OFFICE14\MSO.DLL",
                    Evidence = @"C:\Program Files (x86)\Common Files\Microsoft Shared\OFFICE14\MSO.DLL"
                },
                new CheckResult
                {
                    Title = "Office 2010 Tools",
                    Installed = installed,
                    Path = string.Empty,
                    Evidence = @"HKLM\SOFTWARE\Microsoft\Office\14.0\Common\InstallRoot"
                }
            };

            if (string.Equals(state, "installed", StringComparison.OrdinalIgnoreCase))
            {
                RenderRows(true, true, false, 0);
                return;
            }

            if (string.Equals(state, "installing", StringComparison.OrdinalIgnoreCase))
            {
                RenderRows(false, false, true, 68);
                return;
            }

            RenderRows(false, false, false, 0);
        }

        private void RefreshChecks()
        {
            _results = OfficeCheck.Run();
            RenderRows(_results[0].Installed, _results[1].Installed, false, 0);
        }

        private void RenderRows(bool sharedInstalled, bool toolsInstalled, bool working, int percent)
        {
            int missing = (sharedInstalled ? 0 : 1) + (toolsInstalled ? 0 : 1);

            if (working)
            {
                SetCountChip("بيثّت دلوقتي…", BlueBack, BlueDot, BlueText, true);
                DescriptionText.Text = "بيثّت المكوّنات الناقصة، استنى لحد ما يخلص";
                SetPrimary("بيثّت…", true, false);
                RefreshButton.IsEnabled = false;

                StyleRow(1, "Office Shared Features", "working", percent);
                StyleRow(2, "Office 2010 Tools", "queued", 0);
                return;
            }

            StopPulse();
            RefreshButton.IsEnabled = true;

            if (missing == 0)
            {
                SetCountChip("٢ مكوّنات، الاتنين متثبتين", GreenBack, GreenDot, GreenText, false);
                DescriptionText.Text = "كل حاجة متثبتة، مفيش حاجة ناقصة";
                SetPrimary("إعادة التثبيت", false, true);
            }
            else
            {
                SetCountChip(
                    missing == 2 ? "٢ مكوّنات، الاتنين ناقصين" : "٢ مكوّنات، واحد ناقص",
                    AmberBack,
                    AmberDot,
                    AmberText,
                    false);
                DescriptionText.Text = "الاتنين مطلوبين عشان القوائم تطلع بالاتجاه الصح جوه البرنامج";
                SetPrimary("ثبّت الناقص", false, false);
            }

            StyleRow(1, "Office Shared Features", sharedInstalled ? "installed" : "missing", 0);
            StyleRow(2, "Office 2010 Tools", toolsInstalled ? "installed" : "missing", 0);
        }

        private void StyleRow(int row, string title, string state, int percent)
        {
            Border chip = row == 1 ? Row1Chip : Row2Chip;
            Ellipse dot = row == 1 ? Row1ChipDot : Row2ChipDot;
            TextBlock chipText = row == 1 ? Row1ChipText : Row2ChipText;
            Border tile = row == 1 ? Row1GlyphTile : Row2GlyphTile;
            TextBlock glyph = row == 1 ? Row1GlyphText : Row2GlyphText;
            TextBlock name;
            TextBlock link = row == 1 ? Row1Link : Row2Link;
            TextBlock note = row == 1 ? Row1Note : Row2Note;
            Grid progress = row == 1 ? Row1ProgressPanel : Row2ProgressPanel;
            Border fill = row == 1 ? Row1ProgressFill : Row2ProgressFill;
            TextBlock progressText = row == 1 ? Row1ProgressText : Row2ProgressText;

            if (row == 1)
            {
                name = Row1Name;
            }
            else
            {
                name = Row2Name;
            }

            name.Text = title;

            CheckResult? result = null;
            if (_results.Count > row - 1 && !string.Equals(state, "working", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(state, "queued", StringComparison.OrdinalIgnoreCase))
            {
                result = _results[row - 1];
            }

            switch (state)
            {
                case "installed":
                    Paint(chip, dot, chipText, GreenBack, GreenDot, GreenText, "متثبت");
                    PaintTile(tile, glyph, GreenBack, GreenText, "✓");
                    break;
                case "working":
                    Paint(chip, dot, chipText, BlueBack, BlueDot, BlueText, "بيثبت");
                    PaintTile(tile, glyph, BlueBack, BlueText, "↓");
                    break;
                case "queued":
                    Paint(chip, dot, chipText, GreyBack, GreyDot, GreyText, "في الانتظار");
                    PaintTile(tile, glyph, GreyBack, GreyText, "…");
                    break;
                default:
                    Paint(chip, dot, chipText, AmberBack, AmberDot, AmberText, "مش متثبت");
                    PaintTile(tile, glyph, AmberBack, AmberText, "!");
                    break;
            }

            progress.Visibility = state == "working" || state == "queued" ? Visibility.Visible : Visibility.Collapsed;
            if (progress.Visibility == Visibility.Visible)
            {
                progressText.Text = ArabicNumber(percent) + "٪";
                fill.Width = 0;
                fill.Tag = percent;
                progress.SizeChanged -= Progress_SizeChanged;
                progress.SizeChanged += Progress_SizeChanged;
                Dispatcher.BeginInvoke(new Action(() => SizeFill(progress, fill, percent)));
            }

            // Evidence lines: one per row. Shared shows the mso.dll path link, Tools shows the registry key.
            if (result != null)
            {
                if (row == 1)
                {
                    string path = result.Path ?? string.Empty;
                    link.Text = path;
                    link.Tag = path;
                    link.Visibility = string.IsNullOrEmpty(path) ? Visibility.Collapsed : Visibility.Visible;
                    note.Text = result.Evidence;
                    note.Visibility = string.IsNullOrEmpty(path) ? Visibility.Visible : Visibility.Collapsed;
                }
                else
                {
                    link.Text = string.Empty;
                    link.Tag = null;
                    link.Visibility = Visibility.Collapsed;
                    note.Text = result.Evidence;
                    note.Visibility = Visibility.Visible;
                }
            }
            else
            {
                link.Visibility = Visibility.Collapsed;
                note.Visibility = Visibility.Collapsed;
            }
        }

        private void Progress_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (sender is Grid grid)
            {
                Border? fill = grid == Row1ProgressPanel ? Row1ProgressFill : Row2ProgressFill;
                if (fill?.Tag is int percent)
                {
                    SizeFill(grid, fill, percent);
                }
            }
        }

        private static void SizeFill(Grid grid, Border fill, int percent)
        {
            double width = grid.ActualWidth;
            double textWidth = 44;
            double available = Math.Max(0, width - textWidth);
            fill.Width = Math.Round(available * percent / 100.0);
        }

        private static void Paint(Border chip, Ellipse dot, TextBlock text, Brush back, Brush dotBrush, Brush fore, string label)
        {
            chip.Background = back;
            dot.Fill = dotBrush;
            text.Foreground = fore;
            text.Text = label;
        }

        private static void PaintTile(Border tile, TextBlock glyph, Brush back, Brush fore, string mark)
        {
            tile.Background = back;
            glyph.Foreground = fore;
            glyph.Text = mark;
        }

        private void SetCountChip(string text, Brush back, Brush dot, Brush fore, bool spinning)
        {
            CountChip.Background = back;
            CountDot.Fill = dot;
            CountText.Foreground = fore;
            CountText.Text = text;

            if (spinning)
            {
                StartPulse();
            }
            else
            {
                StopPulse();
            }
        }

        private void StartPulse()
        {
            StopPulse();
            DoubleAnimation animation = new DoubleAnimation(0.25, 1, TimeSpan.FromMilliseconds(600))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };
            _pulse = new Storyboard();
            _pulse.Children.Add(animation);
            Storyboard.SetTarget(animation, CountDot);
            Storyboard.SetTargetProperty(animation, new PropertyPath("Opacity"));
            _pulse.Begin();
        }

        private void StopPulse()
        {
            if (_pulse != null)
            {
                _pulse.Stop();
                _pulse = null;
            }

            CountDot.Opacity = 1;
        }

        private void SetPrimary(string text, bool busy, bool outline)
        {
            PrimaryButton.Content = text;
            PrimaryButton.IsEnabled = !busy && !_installing && !_checking;
            PrimaryButton.Style = (Style)FindResource(outline ? "OutlineButton" : "AccentButton");
        }

        private static string ArabicNumber(int value)
        {
            char[] digits = { '٠', '١', '٢', '٣', '٤', '٥', '٦', '٧', '٨', '٩' };
            string text = value.ToString();
            char[] result = new char[text.Length];
            for (int i = 0; i < text.Length; i++)
            {
                result[i] = digits[text[i] - '0'];
            }

            return new string(result);
        }

        private void Row1Link_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            OpenPath(Row1Link.Tag as string);
        }

        private void Row2Link_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            OpenPath(Row2Link.Tag as string);
        }

        private void OpenPath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            try
            {
                if (File.Exists(path))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"") { UseShellExecute = true });
                }
                else if (Directory.Exists(path))
                {
                    Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"") { UseShellExecute = true });
                }
                else
                {
                    MessageBox.Show(this, "المسار ده مش موجود على الجهاز: " + path, "ICS Desktop Setup", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "مقدرتش أفتح المسار: " + ex.Message, "ICS Desktop Setup", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            if (_installing || _checking)
            {
                return;
            }

            RefreshChecks();
        }

        private async void Primary_Click(object sender, RoutedEventArgs e)
        {
            if (_installing || _checking)
            {
                return;
            }

            if (!EnsureOfficeFolder())
            {
                return;
            }

            if (!Elevation.IsElevated())
            {
                string arguments = "--elevated-install --office " + Quote(_officeFolder ?? string.Empty);
                string error;
                if (Elevation.TryRelaunch(arguments, out error))
                {
                    Close();
                    return;
                }

                MessageBox.Show(this, "مقدرتش أبدأ التثبيت بصلاحيات مسؤول: " + error, "ICS Desktop Setup", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await RunInstallAsync();
        }

        private bool EnsureOfficeFolder()
        {
            if (!string.IsNullOrWhiteSpace(_officeFolder) && OfficeInstaller.IsValidOfficeFolder(_officeFolder!))
            {
                return true;
            }

            string candidate = System.IO.Path.Combine(AppContext.BaseDirectory, "Office");
            if (OfficeInstaller.IsValidOfficeFolder(candidate))
            {
                _officeFolder = candidate;
                return true;
            }

            OpenFolderDialog dialog = new OpenFolderDialog
            {
                Title = "اختار مجلد Office (فيه setup.exe و install.xml)",
                Multiselect = false
            };

            if (dialog.ShowDialog(this) != true || string.IsNullOrWhiteSpace(dialog.FolderName))
            {
                return false;
            }

            if (!OfficeInstaller.IsValidOfficeFolder(dialog.FolderName))
            {
                MessageBox.Show(this, "المجلد لازم يكون فيه setup.exe و install.xml.", "ICS Desktop Setup", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            _officeFolder = dialog.FolderName;
            return true;
        }

        private async Task RunInstallAsync()
        {
            if (string.IsNullOrWhiteSpace(_officeFolder) || !OfficeInstaller.IsValidOfficeFolder(_officeFolder!))
            {
                MessageBox.Show(this, "اختار مجلد Office الأول.", "ICS Desktop Setup", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _installing = true;
            RenderRows(false, false, true, 10);
            PrimaryButton.IsEnabled = false;

            IProgress<string> log = new Progress<string>(line =>
            {
                if (line.Contains("mso.dll", StringComparison.OrdinalIgnoreCase))
                {
                    StyleRow(1, "Office Shared Features", "working", 80);
                }
            });

            try
            {
                bool ok = await OfficeInstaller.InstallSharedAsync(_officeFolder!, log, CancellationToken.None);
                _results = OfficeCheck.Run();

                if (ok && _results[0].Installed)
                {
                    MessageBox.Show(this, "تم تثبيت Office Shared Features، و mso.dll اتأكد إنه موجود.", "ICS Desktop Setup", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(this, "التثبيت ما اتمش. mso.dll لسه مش موجود على الجهاز.", "ICS Desktop Setup", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "التثبيت وقف: " + ex.Message, "ICS Desktop Setup", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _installing = false;
                RefreshChecks();
            }
        }

        private static string Quote(string value)
        {
            return "\"" + value + "\"";
        }
    }
}
