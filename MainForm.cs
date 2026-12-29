using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace IcsDesktopSetup
{
    public partial class MainForm : Form
    {
        private static readonly Color PageBack = Color.White;
        private static readonly Color CardBack = Color.FromArgb(247, 249, 252);
        private static readonly Color TextDark = Color.FromArgb(15, 23, 42);
        private static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        private static readonly Color Primary = Color.FromArgb(37, 99, 235);
        private static readonly Font TitleFont = new Font("Segoe UI", 18F, FontStyle.Bold);
        private static readonly Font SubtitleFont = new Font("Segoe UI", 9.5F);
        private static readonly Font CardTitleFont = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        private static readonly Font EvidenceFont = new Font("Segoe UI", 8.5F);
        private static readonly Font ChipFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        private static readonly Font ButtonFont = new Font("Segoe UI", 10F, FontStyle.Bold);

        private readonly Panel _cardOne = new Panel();
        private readonly Panel _cardTwo = new Panel();
        private readonly Label _statusLabel = new Label();
        private readonly TextBox _folderBox = new TextBox();
        private readonly Button _browseButton = new Button();
        private readonly TextBox _log = new TextBox();
        private readonly Button _installButton = new Button();
        private readonly Button _refreshButton = new Button();

        private List<CheckResult> _results = new List<CheckResult>();
        private CancellationTokenSource? _cts;
        private string? _officeFolder;
        private bool _installing;

        public MainForm()
        {
            InitializeComponent();
            BuildUi();
            RefreshChecks();
        }

        public void SetOfficeFolder(string? folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                return;
            }

            _officeFolder = folder;
            _folderBox.Text = folder;
            UpdateState();
        }

        public async void StartInstallFromArguments()
        {
            await RunInstallAsync();
        }

        private void BuildUi()
        {
            SuspendLayout();

            Text = "ICS Desktop Setup — فحص متطلبات Office";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimumSize = Size.Empty;
            MaximumSize = Size.Empty;
            ClientSize = new Size(900, 470);
            BackColor = PageBack;
            RightToLeft = RightToLeft.No;
            Font = SubtitleFont;

            Controls.Add(MakeText("فحص متطلبات Office", TitleFont, TextDark, 860, 24, 700));
            Controls.Add(MakeText("البرنامج بيتأكد من مكوّنات Office اللي قوائم برامج VB6 محتاجاها.", SubtitleFont, TextMuted, 860, 62, 700));

            BuildCard(_cardOne, 110);
            BuildCard(_cardTwo, 214);
            Controls.Add(_cardOne);
            Controls.Add(_cardTwo);

            _statusLabel.AutoSize = true;
            _statusLabel.RightToLeft = RightToLeft.Yes;
            _statusLabel.TextAlign = ContentAlignment.MiddleRight;
            _statusLabel.Font = SubtitleFont;
            _statusLabel.ForeColor = TextMuted;
            _statusLabel.Text = string.Empty;
            _statusLabel.Location = new Point(40, 320);
            Controls.Add(_statusLabel);

            _folderBox.Location = new Point(176, 352);
            _folderBox.Size = new Size(684, 26);
            _folderBox.BorderStyle = BorderStyle.FixedSingle;
            _folderBox.ReadOnly = true;
            _folderBox.BackColor = Color.FromArgb(248, 250, 252);
            _folderBox.Font = SubtitleFont;
            _folderBox.TabStop = false;
            Controls.Add(_folderBox);

            _browseButton.Text = "استعراض...";
            _browseButton.Location = new Point(40, 350);
            _browseButton.Size = new Size(124, 32);
            _browseButton.FlatStyle = FlatStyle.Flat;
            _browseButton.FlatAppearance.BorderSize = 1;
            _browseButton.BackColor = Color.White;
            _browseButton.ForeColor = TextDark;
            _browseButton.Font = SubtitleFont;
            _browseButton.Cursor = Cursors.Hand;
            _browseButton.Click += BrowseOffice_Click;
            Controls.Add(_browseButton);

            _log.Location = new Point(40, 400);
            _log.Size = new Size(820, 62);
            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.BorderStyle = BorderStyle.FixedSingle;
            _log.BackColor = Color.FromArgb(248, 250, 252);
            _log.Font = EvidenceFont;
            _log.Visible = false;
            Controls.Add(_log);

            _installButton.Text = "ثبّت الناقص";
            _installButton.Location = new Point(660, 400);
            _installButton.Size = new Size(200, 42);
            _installButton.FlatStyle = FlatStyle.Flat;
            _installButton.FlatAppearance.BorderSize = 0;
            _installButton.BackColor = Primary;
            _installButton.ForeColor = Color.White;
            _installButton.Font = ButtonFont;
            _installButton.Cursor = Cursors.Hand;
            _installButton.Click += Install_Click;
            Controls.Add(_installButton);

            _refreshButton.Text = "إعادة الفحص";
            _refreshButton.Location = new Point(40, 400);
            _refreshButton.Size = new Size(150, 42);
            _refreshButton.FlatStyle = FlatStyle.Flat;
            _refreshButton.FlatAppearance.BorderSize = 1;
            _refreshButton.BackColor = Color.White;
            _refreshButton.ForeColor = TextDark;
            _refreshButton.Font = SubtitleFont;
            _refreshButton.Cursor = Cursors.Hand;
            _refreshButton.Click += (sender, e) => RefreshChecks();
            Controls.Add(_refreshButton);

            ResumeLayout(true);
        }

        private void BuildCard(Panel card, int top)
        {
            card.Location = new Point(40, top);
            card.Size = new Size(820, 92);
            card.BackColor = CardBack;
            card.Controls.Clear();
        }

        private static Label MakeText(string text, Font font, Color color, int rightEdge, int top, int maxWidth)
        {
            Label label = new Label
            {
                AutoSize = true,
                RightToLeft = RightToLeft.Yes,
                TextAlign = ContentAlignment.MiddleRight,
                Font = font,
                ForeColor = color,
                Text = text,
                MaximumSize = new Size(maxWidth, 0)
            };

            Size preferred = label.GetPreferredSize(new Size(maxWidth, 0));
            label.Size = preferred;
            label.Location = new Point(Math.Max(0, rightEdge - preferred.Width), top);
            return label;
        }

        private void RefreshChecks()
        {
            _results = OfficeCheck.Run();

            FillCard(_cardOne, _results[0]);
            FillCard(_cardTwo, _results[1]);

            UpdateState();
        }

        private void FillCard(Panel card, CheckResult result)
        {
            card.Controls.Clear();

            Label chip = new Label
            {
                AutoSize = false,
                Size = new Size(96, 26),
                Location = new Point(card.Width - 116, 14),
                TextAlign = ContentAlignment.MiddleCenter,
                RightToLeft = RightToLeft.Yes,
                Font = ChipFont,
                Text = result.Installed ? "متثبت" : "مش متثبت"
            };
            chip.BackColor = result.Installed ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226);
            chip.ForeColor = result.Installed ? Color.FromArgb(22, 101, 52) : Color.FromArgb(153, 27, 27);
            card.Controls.Add(chip);

            card.Controls.Add(MakeText(result.Title, CardTitleFont, TextDark, card.Width - 132, 12, 560));
            card.Controls.Add(MakeText(result.Evidence, EvidenceFont, TextMuted, card.Width - 132, 42, 560));
        }

        private void UpdateState()
        {
            if (_results.Count < 2)
            {
                return;
            }

            bool sharedMissing = !_results[0].Installed;
            bool toolsMissing = !_results[1].Installed;
            bool anythingMissing = sharedMissing || toolsMissing;

            _browseButton.Visible = sharedMissing;
            _folderBox.Visible = sharedMissing;

            if (sharedMissing && string.IsNullOrWhiteSpace(_officeFolder))
            {
                string candidate = Path.Combine(AppContext.BaseDirectory, "Office");
                if (OfficeInstaller.IsValidOfficeFolder(candidate))
                {
                    _officeFolder = candidate;
                    _folderBox.Text = candidate;
                }
            }

            _installButton.Enabled = sharedMissing && !_installing && !string.IsNullOrWhiteSpace(_officeFolder);
            _installButton.Text = _installing
                ? "جاري التثبيت..."
                : (sharedMissing ? "ثبّت الناقص" : "كل حاجة متثبتة");
            _refreshButton.Enabled = !_installing;

            if (!anythingMissing)
            {
                SetStatus("كل المكوّنات متثبتة على الجهاز، مفيش حاجة محتاجة تثبيت.", Color.FromArgb(22, 101, 52));
                return;
            }

            if (sharedMissing && string.IsNullOrWhiteSpace(_officeFolder))
            {
                SetStatus("Office Shared Features ناقص. اختار مجلد Office (فيه setup.exe و install.xml) عشان تثبيته.", Color.FromArgb(153, 27, 27));
                return;
            }

            if (sharedMissing)
            {
                SetStatus("Office Shared Features ناقص وجاهز للتثبيت من المجلد المختار.", Color.FromArgb(146, 64, 14));
                return;
            }

            SetStatus("Office Shared Features متثبت. Office 2010 Tools ناقص ومحتاج تثبيت Office منفصل.", Color.FromArgb(146, 64, 14));
        }

        private void SetStatus(string text, Color color)
        {
            _statusLabel.Text = text;
            _statusLabel.ForeColor = color;
            Size preferred = _statusLabel.GetPreferredSize(new Size(820, 0));
            _statusLabel.Size = preferred;
            _statusLabel.Location = new Point(Math.Max(40, 860 - preferred.Width), 320);
        }

        private void BrowseOffice_Click(object? sender, EventArgs e)
        {
            using FolderBrowserDialog dialog = new FolderBrowserDialog
            {
                Description = "اختار مجلد Office (فيه setup.exe و install.xml)",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = false
            };

            if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.SelectedPath))
            {
                return;
            }

            if (!OfficeInstaller.IsValidOfficeFolder(dialog.SelectedPath))
            {
                ShowInfo("المجلد لازم يكون فيه setup.exe و install.xml.", MessageBoxIcon.Warning);
                return;
            }

            _officeFolder = dialog.SelectedPath;
            _folderBox.Text = _officeFolder;
            UpdateState();
        }

        private async void Install_Click(object? sender, EventArgs e)
        {
            if (_installing)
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

                ShowInfo("مقدرتش أبدأ التثبيت بصلاحيات مسؤول: " + error, MessageBoxIcon.Warning);
                return;
            }

            await RunInstallAsync();
        }

        private async Task RunInstallAsync()
        {
            if (string.IsNullOrWhiteSpace(_officeFolder) || !OfficeInstaller.IsValidOfficeFolder(_officeFolder!))
            {
                ShowInfo("اختار مجلد Office الأول.", MessageBoxIcon.Warning);
                return;
            }

            _installing = true;
            _cts = new CancellationTokenSource();
            SetLogVisible(true);
            _log.Clear();
            AppendLog("بدء تثبيت Office Shared Features من " + _officeFolder);
            UpdateState();

            IProgress<string> log = new Progress<string>(AppendLog);

            try
            {
                bool ok = await OfficeInstaller.InstallSharedAsync(_officeFolder!, log, _cts.Token);
                RefreshChecks();

                if (ok && _results[0].Installed)
                {
                    AppendLog("تم التثبيت و mso.dll موجود.");
                    ShowInfo("تم تثبيت Office Shared Features، و mso.dll اتأكد إنه موجود.", MessageBoxIcon.Information);
                }
                else
                {
                    AppendLog("التثبيت ما اتمش: mso.dll لسه مش موجود.");
                    ShowInfo("التثبيت ما اتمش. mso.dll لسه مش موجود على الجهاز.", MessageBoxIcon.Error);
                }
            }
            catch (OperationCanceledException)
            {
                AppendLog("اتلغى التثبيت.");
            }
            catch (Exception ex)
            {
                AppendLog("خطأ: " + ex.Message);
                ShowInfo("التثبيت وقف: " + ex.Message, MessageBoxIcon.Error);
            }
            finally
            {
                _installing = false;
                _cts?.Dispose();
                _cts = null;
                SetLogVisible(false);
                UpdateState();
            }
        }

        private void SetLogVisible(bool visible)
        {
            _log.Visible = visible;
            int buttonsTop = visible ? 480 : 400;
            _installButton.Top = buttonsTop;
            _refreshButton.Top = buttonsTop;
            ClientSize = new Size(900, visible ? 560 : 470);
        }

        private void AppendLog(string message)
        {
            _log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + message + Environment.NewLine);
        }

        private static string Quote(string value)
        {
            return "\"" + value + "\"";
        }

        private void ShowInfo(string message, MessageBoxIcon icon)
        {
            MessageBox.Show(
                message,
                "ICS Desktop Setup",
                MessageBoxButtons.OK,
                icon,
                MessageBoxDefaultButton.Button1,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }
    }
}
