using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace IcsDesktopSetup
{
    public partial class MainForm : Form
    {
        private static readonly Color PageBack = Color.FromArgb(241, 243, 247);
        private static readonly Color SurfaceBack = Color.White;
        private static readonly Color BorderLine = Color.FromArgb(227, 231, 238);
        private static readonly Color HairLine = Color.FromArgb(237, 240, 244);
        private static readonly Color TextDark = Color.FromArgb(15, 23, 42);
        private static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        private static readonly Color Primary = Color.FromArgb(76, 86, 216);
        private static readonly Color PrimaryText = Color.White;
        private static readonly Color DisabledBack = Color.FromArgb(229, 231, 235);
        private static readonly Color DisabledText = Color.FromArgb(156, 163, 175);
        private static readonly Color OkBack = Color.FromArgb(220, 252, 231);
        private static readonly Color OkText = Color.FromArgb(22, 101, 52);
        private static readonly Color BadBack = Color.FromArgb(254, 243, 199);
        private static readonly Color BadText = Color.FromArgb(146, 64, 14);

        private static readonly Font HeaderFont = new Font("Segoe UI", 12.5F, FontStyle.Bold);
        private static readonly Font CountFont = new Font("Segoe UI", 9F);
        private static readonly Font NameFont = new Font("Segoe UI", 11F, FontStyle.Bold);
        private static readonly Font EvidenceFont = new Font("Segoe UI", 8.5F);
        private static readonly Font PillFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        private static readonly Font GlyphFont = new Font("Segoe UI", 10F, FontStyle.Bold);
        private static readonly Font ButtonFont = new Font("Segoe UI", 10F, FontStyle.Bold);
        private static readonly Font QuietFont = new Font("Segoe UI", 9.5F);

        private const int SurfaceLeft = 24;
        private const int SurfaceTop = 20;
        private const int SurfaceWidth = 852;
        private const int HeaderHeight = 56;
        private const int RowHeight = 76;
        private const int SurfaceHeight = HeaderHeight + RowHeight + 1 + RowHeight;

        private readonly Panel _surface = new Panel();
        private readonly Label _countLabel = new Label();
        private readonly Label[] _names = new Label[2];
        private readonly Label[] _evidences = new Label[2];
        private readonly Label[] _pills = new Label[2];
        private readonly Label[] _glyphs = new Label[2];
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
            UpdateState();
        }

        public async void StartInstallFromArguments()
        {
            await RunInstallAsync();
        }

        private void BuildUi()
        {
            SuspendLayout();

            Text = "ICS Desktop Setup — متطلبات Office";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimumSize = Size.Empty;
            MaximumSize = Size.Empty;
            ClientSize = new Size(900, 320);
            BackColor = PageBack;
            RightToLeft = RightToLeft.No;
            Font = CountFont;

            _surface.Location = new Point(SurfaceLeft, SurfaceTop);
            _surface.Size = new Size(SurfaceWidth, SurfaceHeight);
            _surface.BackColor = SurfaceBack;
            Controls.Add(_surface);

            AddBorder(SurfaceLeft, SurfaceTop, SurfaceWidth, 1);
            AddBorder(SurfaceLeft, SurfaceTop + SurfaceHeight - 1, SurfaceWidth, 1);
            AddBorder(SurfaceLeft, SurfaceTop, 1, SurfaceHeight);
            AddBorder(SurfaceLeft + SurfaceWidth - 1, SurfaceTop, 1, SurfaceHeight);

            Label header = MakeText("مكوّنات Office", HeaderFont, TextDark, SurfaceWidth - 24, 15, 400);
            _surface.Controls.Add(header);

            _countLabel.AutoSize = true;
            _countLabel.RightToLeft = RightToLeft.Yes;
            _countLabel.TextAlign = ContentAlignment.MiddleLeft;
            _countLabel.Font = CountFont;
            _countLabel.ForeColor = TextMuted;
            _countLabel.Text = string.Empty;
            _countLabel.Location = new Point(24, 20);
            _surface.Controls.Add(_countLabel);

            Panel headerLine = new Panel
            {
                Location = new Point(0, HeaderHeight),
                Size = new Size(SurfaceWidth, 1),
                BackColor = HairLine
            };
            _surface.Controls.Add(headerLine);

            BuildRow(0, HeaderHeight);
            BuildRow(1, HeaderHeight + RowHeight + 1);

            Panel rowLine = new Panel
            {
                Location = new Point(0, HeaderHeight + RowHeight),
                Size = new Size(SurfaceWidth, 1),
                BackColor = HairLine
            };
            _surface.Controls.Add(rowLine);

            _log.Location = new Point(SurfaceLeft, SurfaceTop + SurfaceHeight + 22);
            _log.Size = new Size(SurfaceWidth, 56);
            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.BorderStyle = BorderStyle.FixedSingle;
            _log.BackColor = Color.FromArgb(248, 250, 252);
            _log.Font = EvidenceFont;
            _log.Visible = false;
            Controls.Add(_log);

            _installButton.Text = "ثبّت الناقص";
            _installButton.Location = new Point(SurfaceLeft + SurfaceWidth - 150, 252);
            _installButton.Size = new Size(150, 44);
            _installButton.FlatStyle = FlatStyle.Flat;
            _installButton.FlatAppearance.BorderSize = 0;
            _installButton.BackColor = Primary;
            _installButton.ForeColor = PrimaryText;
            _installButton.Font = ButtonFont;
            _installButton.Cursor = Cursors.Hand;
            _installButton.Click += Install_Click;
            Controls.Add(_installButton);

            _refreshButton.Text = "↻  إعادة الفحص";
            _refreshButton.Location = new Point(SurfaceLeft, 252);
            _refreshButton.Size = new Size(150, 44);
            _refreshButton.FlatStyle = FlatStyle.Flat;
            _refreshButton.FlatAppearance.BorderSize = 0;
            _refreshButton.BackColor = PageBack;
            _refreshButton.ForeColor = Color.FromArgb(71, 85, 105);
            _refreshButton.Font = QuietFont;
            _refreshButton.Cursor = Cursors.Hand;
            _refreshButton.Click += (sender, e) => RefreshChecks();
            Controls.Add(_refreshButton);

            ResumeLayout(true);
        }

        private void AddBorder(int left, int top, int width, int height)
        {
            Panel line = new Panel
            {
                Location = new Point(left, top),
                Size = new Size(width, height),
                BackColor = BorderLine
            };
            Controls.Add(line);
        }

        private void BuildRow(int index, int top)
        {
            Label pill = new Label
            {
                AutoSize = false,
                Size = new Size(88, 30),
                Location = new Point(24, top + 23),
                TextAlign = ContentAlignment.MiddleCenter,
                RightToLeft = RightToLeft.Yes,
                Font = PillFont,
                Text = string.Empty
            };
            RoundCorners(pill, 15);
            _surface.Controls.Add(pill);
            _pills[index] = pill;

            Label glyph = new Label
            {
                AutoSize = false,
                Size = new Size(28, 28),
                Location = new Point(SurfaceWidth - 24 - 28, top + 24),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = GlyphFont,
                Text = string.Empty
            };
            MakeCircle(glyph);
            _surface.Controls.Add(glyph);
            _glyphs[index] = glyph;

            Label name = MakeText(string.Empty, NameFont, TextDark, SurfaceWidth - 68, top + 15, 520);
            _surface.Controls.Add(name);
            _names[index] = name;

            Label evidence = MakeText(string.Empty, EvidenceFont, TextMuted, SurfaceWidth - 68, top + 41, 600);
            _surface.Controls.Add(evidence);
            _evidences[index] = evidence;
        }

        private static void RoundCorners(Control control, int radius)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(0, 0, radius * 2, radius * 2, 180, 90);
                path.AddArc(control.Width - (radius * 2) - 1, 0, radius * 2, radius * 2, 270, 90);
                path.AddArc(control.Width - (radius * 2) - 1, control.Height - (radius * 2) - 1, radius * 2, radius * 2, 0, 90);
                path.AddArc(0, control.Height - (radius * 2) - 1, radius * 2, radius * 2, 90, 90);
                path.CloseFigure();
                control.Region = new Region(path);
            }
        }

        private static void MakeCircle(Control control)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(0, 0, control.Width, control.Height);
                control.Region = new Region(path);
            }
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

            for (int i = 0; i < 2 && i < _results.Count; i++)
            {
                FillRow(i, _results[i]);
            }

            UpdateState();
        }

        private void FillRow(int index, CheckResult result)
        {
            Label pill = _pills[index];
            pill.Text = result.Installed ? "متثبت" : "مش متثبت";
            pill.BackColor = result.Installed ? OkBack : BadBack;
            pill.ForeColor = result.Installed ? OkText : BadText;

            Label glyph = _glyphs[index];
            glyph.Text = result.Installed ? "✓" : "!";
            glyph.BackColor = result.Installed ? OkBack : BadBack;
            glyph.ForeColor = result.Installed ? OkText : BadText;

            Label name = _names[index];
            name.Text = result.Title;
            Size nameSize = name.GetPreferredSize(new Size(520, 0));
            name.Size = nameSize;
            name.Location = new Point(Math.Max(0, SurfaceWidth - 68 - nameSize.Width), HeaderHeight + (index * (RowHeight + 1)) + 15);

            Label evidence = _evidences[index];
            evidence.Text = result.Evidence;
            Size evidenceSize = evidence.GetPreferredSize(new Size(600, 0));
            evidence.Size = evidenceSize;
            evidence.Location = new Point(Math.Max(0, SurfaceWidth - 68 - evidenceSize.Width), HeaderHeight + (index * (RowHeight + 1)) + 41);
        }

        private void UpdateState()
        {
            if (_results.Count < 2)
            {
                return;
            }

            bool sharedMissing = !_results[0].Installed;
            bool toolsMissing = !_results[1].Installed;
            int missing = (sharedMissing ? 1 : 0) + (toolsMissing ? 1 : 0);

            _countLabel.Text = "2 مكوّنات · " + (missing == 0 ? "كلها متثبتة" : missing == 1 ? "واحد ناقص" : "الاتنين ناقصين");
            Size countSize = _countLabel.GetPreferredSize(new Size(400, 0));
            _countLabel.Size = countSize;

            _installButton.Enabled = sharedMissing && !_installing;
            _installButton.Text = _installing
                ? "جاري التثبيت..."
                : (sharedMissing ? "ثبّت الناقص" : "كل حاجة متثبتة");
            _installButton.BackColor = _installButton.Enabled ? Primary : DisabledBack;
            _installButton.ForeColor = _installButton.Enabled ? PrimaryText : DisabledText;
            _refreshButton.Enabled = !_installing;
        }

        private bool EnsureOfficeFolder()
        {
            if (!string.IsNullOrWhiteSpace(_officeFolder) && OfficeInstaller.IsValidOfficeFolder(_officeFolder!))
            {
                return true;
            }

            string candidate = Path.Combine(AppContext.BaseDirectory, "Office");
            if (OfficeInstaller.IsValidOfficeFolder(candidate))
            {
                _officeFolder = candidate;
                return true;
            }

            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "اختار مجلد Office (فيه setup.exe و install.xml)";
                dialog.UseDescriptionForTitle = true;
                dialog.ShowNewFolderButton = false;

                if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.SelectedPath))
                {
                    return false;
                }

                if (!OfficeInstaller.IsValidOfficeFolder(dialog.SelectedPath))
                {
                    ShowInfo("المجلد لازم يكون فيه setup.exe و install.xml.", MessageBoxIcon.Warning);
                    return false;
                }

                _officeFolder = dialog.SelectedPath;
                return true;
            }
        }

        private async void Install_Click(object? sender, EventArgs e)
        {
            if (_installing)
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
            int buttonsTop = visible ? 316 : 252;
            _installButton.Top = buttonsTop;
            _refreshButton.Top = buttonsTop;
            ClientSize = new Size(900, visible ? 384 : 320);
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
