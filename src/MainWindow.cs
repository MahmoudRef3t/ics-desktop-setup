using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace IcsDesktopSetup
{
    public sealed class MainWindow : Window
    {
        private sealed class RowUi
        {
            public string Key = string.Empty;
            public Border Root = null!;
            public Pill Pill = null!;
            public TextBlock Name = null!;
            public TextBlock Evidence = null!;
            public Border BarHost = null!;
            public ProgressBar Bar = null!;
        }

        private readonly List<RowUi> _rows = new List<RowUi>();
        private readonly RowUi _officeRow;
        private readonly Pill _summaryPill;
        private readonly TextBlock _summaryText;
        private readonly TextBlock _lastRunText;
        private readonly Border _messageBox;
        private readonly TextBlock _messageText;
        private readonly Button _primary;
        private readonly Button _refresh;

        private bool _busy;
        private string? _officeFolder;
        private int _missingCount;
        private string _lastRun;

        public event Action<bool>? RunFinished;

        public MainWindow()
        {
            Title = "ICS Desktop Setup - متطلبات Office";
            Width = 780;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Theme.Window;
            FontFamily = Theme.Ui;
            FlowDirection = FlowDirection.RightToLeft;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            _lastRun = State.LoadLastRun();

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            _summaryPill = new Pill();
            _summaryText = Ui.Text(string.Empty, 11.5, Theme.InkSoft);
            _lastRunText = Ui.Text(string.Empty, 10.5, Theme.InkFaint);

            grid.Children.Add(BuildHeader());
            Grid.SetRow((UIElement)grid.Children[0], 0);

            StackPanel list = new StackPanel();
            foreach (string title in new[] { "Office Shared Features (mso.dll)", "Office 2010 Tools" })
            {
                RowUi row = BuildRow(title, null);
                _rows.Add(row);
                list.Children.Add(row.Root);
                list.Children.Add(Ui.Separator());
            }

            _officeRow = BuildRow("تسطيب Office", "خطوة");
            list.Children.Add(_officeRow.Root);

            Border listHost = new Border { Child = list };
            grid.Children.Add(listHost);
            Grid.SetRow(listHost, 1);

            _messageText = Ui.Text(string.Empty, 11.5, Theme.BadInk);
            _messageText.FlowDirection = FlowDirection.RightToLeft;
            _messageBox = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = Theme.BadBg,
                Padding = new Thickness(12, 9, 12, 10),
                Margin = new Thickness(18, 0, 18, 14),
                Visibility = Visibility.Collapsed,
                Child = _messageText
            };
            grid.Children.Add(_messageBox);
            Grid.SetRow(_messageBox, 2);

            _refresh = Ui.Button("إعادة الفحص", false);
            _refresh.Click += (s, e) => RunChecks("فحص");

            _primary = Ui.Button("ثبّت الناقص", true);
            _primary.Click += (s, e) => OnPrimary();

            Grid footer = new Grid { Margin = new Thickness(18, 0, 18, 0) };
            footer.Children.Add(_refresh);
            _refresh.HorizontalAlignment = HorizontalAlignment.Left;
            footer.Children.Add(_primary);
            _primary.HorizontalAlignment = HorizontalAlignment.Right;

            Border footerHost = new Border
            {
                Background = Theme.Footer,
                BorderBrush = Theme.Line,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(0, 12, 0, 12),
                Margin = new Thickness(0, 0, 0, 0),
                CornerRadius = new CornerRadius(0, 0, 14, 14),
                Child = footer
            };
            grid.Children.Add(footerHost);
            Grid.SetRow(footerHost, 3);

            Border card = new Border
            {
                Background = Theme.Card,
                BorderBrush = Theme.Line,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Margin = new Thickness(20),
                Effect = new DropShadowEffect
                {
                    BlurRadius = 18,
                    ShadowDepth = 2,
                    Direction = 270,
                    Opacity = 0.06,
                    Color = (Color)ColorConverter.ConvertFromString("#0F172A")
                },
                Child = grid
            };

            Content = card;

            RunChecks(null);
        }

        private FrameworkElement BuildHeader()
        {
            TextBlock title = Ui.Text("متطلبات Office", 15, Theme.Ink, FontWeights.SemiBold);
            title.FlowDirection = FlowDirection.RightToLeft;
            title.HorizontalAlignment = HorizontalAlignment.Right;

            TextBlock purpose = Ui.Text("المكوّنين اللي برامج VB6 محتاجاهم عشان القوائم ما تتقلبش اتجاهها.", 11, Theme.InkSoft);
            purpose.FlowDirection = FlowDirection.RightToLeft;
            purpose.HorizontalAlignment = HorizontalAlignment.Right;
            purpose.Margin = new Thickness(0, 5, 0, 0);

            _summaryText.FlowDirection = FlowDirection.RightToLeft;
            _summaryText.HorizontalAlignment = HorizontalAlignment.Right;
            _summaryText.Margin = new Thickness(0, 7, 0, 0);
            _summaryText.FontWeight = FontWeights.SemiBold;

            _lastRunText.FlowDirection = FlowDirection.RightToLeft;
            _lastRunText.HorizontalAlignment = HorizontalAlignment.Right;
            _lastRunText.Margin = new Thickness(0, 4, 0, 0);

            StackPanel stack = new StackPanel { Margin = new Thickness(18, 16, 18, 14) };
            stack.Children.Add(title);
            stack.Children.Add(purpose);
            stack.Children.Add(_summaryText);
            stack.Children.Add(_lastRunText);

            Grid header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.Children.Add(stack);
            Grid.SetColumn(stack, 0);

            _summaryPill.Root.HorizontalAlignment = HorizontalAlignment.Left;
            _summaryPill.Root.VerticalAlignment = VerticalAlignment.Center;
            _summaryPill.Root.Margin = new Thickness(18, 16, 0, 14);
            header.Children.Add(_summaryPill.Root);
            Grid.SetColumn(_summaryPill.Root, 1);

            return header;
        }

        private RowUi BuildRow(string name, string? tag)
        {
            RowUi row = new RowUi();
            row.Key = name;

            row.Name = Ui.Text(name, 13, Theme.Ink, FontWeights.SemiBold);
            row.Name.FlowDirection = FlowDirection.RightToLeft;
            row.Name.HorizontalAlignment = HorizontalAlignment.Right;

            row.Evidence = Ui.Mono(string.Empty, 10.5, Theme.InkFaint);
            row.Evidence.Margin = new Thickness(0, 5, 0, 0);
            row.Evidence.HorizontalAlignment = HorizontalAlignment.Stretch;

            row.Bar = new ProgressBar
            {
                Height = 5,
                IsIndeterminate = true,
                Foreground = Theme.Accent,
                Background = Theme.LineSoft,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(0, 9, 0, 0)
            };
            row.BarHost = new Border { Child = row.Bar, Visibility = Visibility.Collapsed, HorizontalAlignment = HorizontalAlignment.Stretch };

            StackPanel stack = new StackPanel();
            if (tag != null)
            {
                TextBlock tagText = Ui.Text(tag, 9.5, Theme.AccentInk, FontWeights.SemiBold);
                tagText.FlowDirection = FlowDirection.RightToLeft;
                Border tagHost = Ui.Round(tagText, 6, Theme.AccentSoft, Brushes.Transparent, new Thickness(6, 2, 6, 3));
                tagHost.VerticalAlignment = VerticalAlignment.Center;
                tagHost.Margin = new Thickness(8, 0, 0, 0);

                StackPanel titleLine = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                titleLine.Children.Add(tagHost);
                titleLine.Children.Add(row.Name);
                stack.Children.Add(titleLine);
            }
            else
            {
                stack.Children.Add(row.Name);
            }

            stack.Children.Add(row.Evidence);
            stack.Children.Add(row.BarHost);
            stack.Margin = new Thickness(14, 0, 0, 0);

            row.Pill = new Pill();

            Grid content = new Grid();
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            content.Children.Add(row.Pill.Root);
            Grid.SetColumn(row.Pill.Root, 0);
            content.Children.Add(stack);
            Grid.SetColumn(stack, 1);

            row.Root = new Border
            {
                Padding = new Thickness(18, 13, 18, 13),
                Child = content,
                Background = Brushes.Transparent
            };

            return row;
        }

        public void SetOfficeFolder(string folder)
        {
            _officeFolder = folder;
            UpdateOfficeRow(false);
        }

        /// <summary>Runs the checks and updates every row, the summary and the last-run line.</summary>
        public void RunChecks(string? reason)
        {
            List<CheckResult> results;
            try
            {
                results = OfficeCheck.Run();
            }
            catch (Exception ex)
            {
                SetMessage("حصلت مشكلة وأنا بفحص المكوّنات: " + ex.Message, true);
                results = new List<CheckResult>();
            }

            _missingCount = 0;
            for (int i = 0; i < _rows.Count && i < results.Count; i++)
            {
                CheckResult result = results[i];
                if (!result.Installed)
                {
                    _missingCount++;
                }

                ApplyRow(_rows[i], result);
            }

            int total = _rows.Count;
            int installed = total - _missingCount;
            _summaryText.Text = "متسطب " + Num.Ar(installed) + " من " + Num.Ar(total);
            _summaryText.Foreground = _missingCount == 0 ? Theme.OkInk : Theme.InkSoft;

            if (_missingCount == 0)
            {
                _summaryPill.Set("الكل متسطب", Theme.OkBg, Theme.OkInk, Theme.OkInk);
            }
            else
            {
                _summaryPill.Set(Num.Ar(_missingCount) + " ناقصين", Theme.WarnBg, Theme.WarnInk, Theme.WarnDot);
            }

            UpdateOfficeRow(_busy);
            _primary.IsEnabled = !_busy && _missingCount > 0;
            _refresh.IsEnabled = !_busy;

            if (reason != null)
            {
                _lastRun = State.SaveLastRun(reason + " — " + (_missingCount == 0 ? "كله متسطب" : Num.Ar(_missingCount) + " ناقصين"));
            }

            ShowLastRun();
        }

        private void ApplyRow(RowUi row, CheckResult result)
        {
            if (result.Installed)
            {
                row.Pill.Set("متسطب", Theme.OkBg, Theme.OkInk, Theme.OkInk);
                row.Evidence.Foreground = result.EvidenceIsPath ? Theme.Link : Theme.InkSoft;
            }
            else
            {
                row.Pill.Set("ناقص", Theme.WarnBg, Theme.WarnInk, Theme.WarnDot);
                row.Evidence.Foreground = Theme.InkFaint;
            }

            row.Evidence.Text = result.Evidence;
            row.BarHost.Visibility = Visibility.Collapsed;
            row.Evidence.Cursor = result.EvidenceIsPath && result.EvidenceExists ? Cursors.Hand : Cursors.Arrow;
            row.Evidence.ToolTip = result.EvidenceIsPath && result.EvidenceExists ? "افتح مكان الملف" : null;

            string path = result.Evidence;
            bool openable = result.EvidenceIsPath && result.EvidenceExists;
            row.Evidence.MouseLeftButtonUp -= Evidence_Click;
            if (openable)
            {
                row.Evidence.Tag = path;
                row.Evidence.MouseLeftButtonUp += Evidence_Click;
            }
        }

        private void Evidence_Click(object sender, MouseButtonEventArgs e)
        {
            TextBlock? block = sender as TextBlock;
            string? path = block?.Tag as string;
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                SetMessage("مقدرتش أفتح مكان الملف: " + ex.Message, true);
            }
        }

        private void UpdateOfficeRow(bool installing)
        {
            string? folder = OfficeInstaller.FindOfficeFolder(_officeFolder);
            _officeRow.Evidence.Text = folder ?? "مجلد Office جنب البرنامج (فيه setup.exe و install.xml)";
            _officeRow.Evidence.Foreground = folder != null ? Theme.InkSoft : Theme.InkFaint;

            if (installing)
            {
                _officeRow.Pill.Set("بيتسطب", Theme.AccentSoft, Theme.AccentInk, Theme.Accent);
                _officeRow.BarHost.Visibility = Visibility.Visible;
                return;
            }

            _officeRow.BarHost.Visibility = Visibility.Collapsed;

            if (_missingCount == 0)
            {
                _officeRow.Pill.Set("مش محتاج", Theme.IdleBg, Theme.IdleInk, Theme.InkFaint);
            }
            else if (folder == null)
            {
                _officeRow.Pill.Set("مستني مجلد Office", Theme.IdleBg, Theme.IdleInk, Theme.InkFaint);
            }
            else
            {
                _officeRow.Pill.Set("جاهز", Theme.IdleBg, Theme.IdleInk, Theme.InkFaint);
            }
        }

        private void ShowLastRun()
        {
            _lastRunText.Text = string.IsNullOrEmpty(_lastRun) ? "لسه ما اتعملش فحص قبل كده." : "آخر تشغيل: " + _lastRun;
        }

        private void OnPrimary()
        {
            if (_busy || _missingCount == 0)
            {
                return;
            }

            string? folder = OfficeInstaller.FindOfficeFolder(_officeFolder);
            if (folder == null)
            {
                SetMessage(OfficeInstaller.MissingFolderMessage(), true);
                return;
            }

            if (!Elevation.IsElevated())
            {
                string arguments = "--install \"" + folder + "\"";
                if (Elevation.TryRelaunch(arguments, out string error))
                {
                    Close();
                    return;
                }

                SetMessage(error, true);
                return;
            }

            StartInstall(folder);
        }

        /// <summary>Used by --install (after the UAC relaunch, and by the test harness).</summary>
        public void StartInstall(string folder)
        {
            if (_busy)
            {
                return;
            }

            _officeFolder = folder;
            _busy = true;
            SetMessage(null, false);
            UpdateOfficeRow(true);
            _primary.IsEnabled = false;
            _refresh.IsEnabled = false;

            Task.Run(() =>
            {
                InstallOutcome outcome;
                try
                {
                    outcome = OfficeInstaller.Install(folder, line => { }, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    outcome = new InstallOutcome { Message = "حصلت مشكلة مش متوقعة أثناء التسطيب: " + ex.Message };
                }

                Dispatcher.Invoke(() => FinishInstall(outcome));
            });
        }

        private void FinishInstall(InstallOutcome outcome)
        {
            _busy = false;
            RunChecks(null);

            _lastRun = State.SaveLastRun("تسطيب — " + (outcome.Success ? "تم" : "ما تمش"));
            ShowLastRun();

            SetMessage(outcome.Message, !outcome.Success);
            _primary.IsEnabled = _missingCount > 0;
            _refresh.IsEnabled = true;

            Action<bool>? finished = RunFinished;
            if (finished != null)
            {
                finished(outcome.Success);
            }
        }

        private void SetMessage(string? text, bool bad)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                _messageBox.Visibility = Visibility.Collapsed;
                _messageText.Text = string.Empty;
                return;
            }

            _messageText.Text = text;
            _messageText.Foreground = bad ? Theme.BadInk : Theme.OkInk;
            _messageBox.Background = bad ? Theme.BadBg : Theme.OkBg;
            _messageBox.Visibility = Visibility.Visible;
        }

        public void PrepareScreenshot()
        {
            _lastRun = "فحص — " + (_missingCount == 0 ? "كله متسطب" : Num.Ar(_missingCount) + " ناقصين");
            ShowLastRun();
        }
    }

    internal static class Num
    {
        private static readonly char[] Arabic = { '\u0660', '\u0661', '\u0662', '\u0663', '\u0664', '\u0665', '\u0666', '\u0667', '\u0668', '\u0669' };

        public static string Ar(int value)
        {
            string text = value.ToString(CultureInfo.InvariantCulture);
            char[] chars = new char[text.Length];
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                chars[i] = c >= '0' && c <= '9' ? Arabic[c - '0'] : c;
            }

            return new string(chars);
        }
    }

    internal static class State
    {
        private static string FilePath()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "IcsDesktopSetup");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "last-run.txt");
        }

        public static string LoadLastRun()
        {
            try
            {
                string path = FilePath();
                if (!File.Exists(path))
                {
                    return string.Empty;
                }

                string[] lines = File.ReadAllLines(path);
                return lines.Length > 0 ? lines[0] : string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        public static string SaveLastRun(string value)
        {
            string stamp;
            try
            {
                stamp = DateTime.Now.ToString("h:mm tt", CultureInfo.GetCultureInfo("ar-EG"));
                File.WriteAllLines(FilePath(), new[] { stamp + " — " + value });
            }
            catch (Exception)
            {
                // The last-run line is a nicety; losing it must never break the screen.
                stamp = string.Empty;
            }

            return stamp.Length > 0 ? stamp + " — " + value : value;
        }
    }
}
