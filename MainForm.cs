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
        private static readonly Color PageBack = Color.FromArgb(245, 247, 250);
        private static readonly Color CardBack = Color.White;
        private static readonly Color BorderColor = Color.FromArgb(226, 232, 240);
        private static readonly Color TextDark = Color.FromArgb(15, 23, 42);
        private static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        private static readonly Color Primary = Color.FromArgb(37, 99, 235);

        private readonly TableLayoutPanel _cards = new TableLayoutPanel();
        private readonly Label _statusLabel = new Label();
        private readonly Panel _folderRow = new Panel();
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
            MinimumSize = new Size(820, 620);
            ClientSize = new Size(900, 660);
            BackColor = PageBack;
            Font = new Font("Segoe UI", 9F);
            RightToLeft = RightToLeft.Yes;

            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 6,
                BackColor = PageBack,
                Padding = new Padding(32, 24, 32, 24)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 216F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));

            root.Controls.Add(BuildHeader(), 0, 0);

            _cards.Dock = DockStyle.Fill;
            _cards.ColumnCount = 1;
            _cards.RowCount = 2;
            _cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _cards.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            _cards.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            root.Controls.Add(_cards, 0, 1);

            _statusLabel.Dock = DockStyle.Fill;
            _statusLabel.TextAlign = ContentAlignment.MiddleRight;
            _statusLabel.RightToLeft = RightToLeft.No;
            _statusLabel.AutoSize = false;
            _statusLabel.Font = new Font("Segoe UI", 9.5F);
            _statusLabel.ForeColor = TextMuted;
            root.Controls.Add(_statusLabel, 0, 2);

            BuildFolderRow();
            root.Controls.Add(_folderRow, 0, 3);

            _log.Dock = DockStyle.Fill;
            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.BorderStyle = BorderStyle.FixedSingle;
            _log.BackColor = CardBack;
            _log.Font = new Font("Segoe UI", 8.5F);
            _log.RightToLeft = RightToLeft.No;
            _log.Visible = false;
            root.Controls.Add(_log, 0, 4);

            root.Controls.Add(BuildFooter(), 0, 5);

            Controls.Add(root);
            DisableMirroring(root);

            ResumeLayout(true);
        }

        private Control BuildHeader()
        {
            TableLayoutPanel header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = PageBack,
                ColumnCount = 1,
                RowCount = 3
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));

            Panel badge = new Panel { Dock = DockStyle.Left, Size = new Size(44, 26), BackColor = Primary };
            Label badgeText = new Label
            {
                Dock = DockStyle.Fill,
                Text = "ICS",
                TextAlign = ContentAlignment.MiddleCenter,
                RightToLeft = RightToLeft.No,
                AutoSize = false,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            badge.Controls.Add(badgeText);

            Label title = new Label
            {
                Dock = DockStyle.Fill,
                Text = "فحص متطلبات Office",
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                AutoSize = false,
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = TextDark
            };

            Label subtitle = new Label
            {
                Dock = DockStyle.Fill,
                Text = "البرنامج بيتأكد من مكوّنات Office اللي قوائم برامج VB6 محتاجاها.",
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                AutoSize = false,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = TextMuted
            };

            header.Controls.Add(badge, 0, 0);
            header.Controls.Add(title, 0, 1);
            header.Controls.Add(subtitle, 0, 2);
            return header;
        }

        private void BuildFolderRow()
        {
            _folderRow.Dock = DockStyle.Fill;
            _folderRow.BackColor = PageBack;
            _folderRow.Visible = false;

            Label label = new Label
            {
                AutoSize = false,
                Location = new Point(0, 8),
                Size = new Size(150, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Text = "مجلد Office:",
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = TextDark
            };

            _browseButton.Text = "استعراض...";
            _browseButton.AutoSize = false;
            _browseButton.Size = new Size(120, 30);
            _browseButton.Location = new Point(0, 6);
            _browseButton.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            StyleSecondaryButton(_browseButton);
            _browseButton.Click += BrowseOffice_Click;

            _folderBox.AutoSize = false;
            _folderBox.Location = new Point(128, 8);
            _folderBox.Size = new Size(558, 26);
            _folderBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _folderBox.BorderStyle = BorderStyle.FixedSingle;
            _folderBox.ReadOnly = true;
            _folderBox.BackColor = CardBack;
            _folderBox.Font = new Font("Segoe UI", 9F);
            _folderBox.RightToLeft = RightToLeft.No;
            _folderBox.TabStop = false;

            _folderRow.Controls.Add(label);
            _folderRow.Controls.Add(_folderBox);
            _folderRow.Controls.Add(_browseButton);
        }

        private Control BuildFooter()
        {
            TableLayoutPanel footer = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = PageBack
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230F));

            _refreshButton.Text = "إعادة الفحص";
            _refreshButton.Dock = DockStyle.Left;
            _refreshButton.Size = new Size(130, 36);
            _refreshButton.Margin = new Padding(0, 12, 0, 0);
            StyleSecondaryButton(_refreshButton);
            _refreshButton.Click += (sender, e) => RefreshChecks();
            footer.Controls.Add(_refreshButton, 0, 0);

            _installButton.Text = "ثبّت الناقص";
            _installButton.Dock = DockStyle.Fill;
            _installButton.Margin = new Padding(0, 8, 0, 8);
            StylePrimaryButton(_installButton);
            _installButton.Click += Install_Click;
            footer.Controls.Add(_installButton, 1, 0);

            return footer;
        }

        private void RefreshChecks()
        {
            _results = OfficeCheck.Run();
            _cards.Controls.Clear();

            for (int index = 0; index < _results.Count; index++)
            {
                _cards.Controls.Add(BuildCard(_results[index]), 0, index);
            }

            UpdateState();
        }

        private Control BuildCard(CheckResult result)
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = CardBack,
                Margin = new Padding(0, 0, 0, 12),
                Padding = new Padding(20, 16, 20, 16)
            };

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = CardBack
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));

            Label chip = new Label
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 2, 0, 2),
                TextAlign = ContentAlignment.MiddleCenter,
                RightToLeft = RightToLeft.No,
                AutoSize = false,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Text = result.Installed ? "متثبت" : "مش متثبت"
            };
            chip.BackColor = result.Installed ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 226, 226);
            chip.ForeColor = result.Installed ? Color.FromArgb(22, 101, 52) : Color.FromArgb(153, 27, 27);

            Label title = new Label
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(12, 0, 0, 0),
                Text = result.Title,
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                AutoSize = false,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = TextDark
            };

            Label evidence = new Label
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(12, 0, 0, 0),
                Text = result.Evidence,
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                AutoSize = false,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = TextMuted,
                AutoEllipsis = true
            };

            layout.Controls.Add(chip, 0, 0);
            layout.SetRowSpan(chip, 2);
            layout.Controls.Add(title, 1, 0);
            layout.Controls.Add(evidence, 1, 1);

            card.Controls.Add(layout);
            return card;
        }

        private void UpdateState()
        {
            if (_results.Count == 0)
            {
                return;
            }

            bool sharedMissing = !_results[0].Installed;
            bool toolsMissing = !_results[1].Installed;
            bool anythingMissing = sharedMissing || toolsMissing;

            _folderRow.Visible = sharedMissing;
            if (sharedMissing && string.IsNullOrWhiteSpace(_officeFolder))
            {
                _officeFolder = FindOfficeFolderNextToExe();
                if (!string.IsNullOrWhiteSpace(_officeFolder))
                {
                    _folderBox.Text = _officeFolder;
                }
            }

            _installButton.Enabled = sharedMissing && !_installing && !string.IsNullOrWhiteSpace(_officeFolder);
            _installButton.Text = _installing
                ? "جاري التثبيت..."
                : (sharedMissing ? "ثبّت الناقص" : "كل حاجة متثبتة");

            _refreshButton.Enabled = !_installing;

            if (!anythingMissing)
            {
                _statusLabel.Text = "كل المكوّنات متثبتة على الجهاز، مفيش حاجة محتاجة تثبيت.";
                _statusLabel.ForeColor = Color.FromArgb(22, 101, 52);
                return;
            }

            if (sharedMissing && string.IsNullOrWhiteSpace(_officeFolder))
            {
                _statusLabel.Text = "Office Shared Features ناقص. اختار مجلد Office (فيه setup.exe و install.xml) عشان تثبيته.";
                _statusLabel.ForeColor = Color.FromArgb(153, 27, 27);
                return;
            }

            if (sharedMissing)
            {
                _statusLabel.Text = "Office Shared Features ناقص وجاهز للتثبيت من المجلد المختار.";
                _statusLabel.ForeColor = Color.FromArgb(146, 64, 14);
                return;
            }

            _statusLabel.Text = "Office Shared Features متثبت. مكوّن Office Tools ناقص ومحتاج تثبيت Office منفصل.";
            _statusLabel.ForeColor = Color.FromArgb(146, 64, 14);
        }

        private static string? FindOfficeFolderNextToExe()
        {
            string candidate = Path.Combine(AppContext.BaseDirectory, "Office");
            return OfficeInstaller.IsValidOfficeFolder(candidate) ? candidate : null;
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
            _log.Visible = true;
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
                UpdateState();
            }
        }

        private void AppendLog(string message)
        {
            _log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + message + Environment.NewLine);
        }

        private static string Quote(string value)
        {
            return "\"" + value + "\"";
        }

        private void StylePrimaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Primary;
            button.ForeColor = Color.White;
            button.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
        }

        private void StyleSecondaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = BorderColor;
            button.BackColor = CardBack;
            button.ForeColor = TextDark;
            button.Font = new Font("Segoe UI", 9F);
            button.Cursor = Cursors.Hand;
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

        private static void DisableMirroring(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is TableLayoutPanel || child is Panel)
                {
                    child.RightToLeft = RightToLeft.No;
                }

                if (child is Label label && label.Dock != DockStyle.None)
                {
                    label.AutoSize = false;
                }

                DisableMirroring(child);
            }
        }
    }
}
