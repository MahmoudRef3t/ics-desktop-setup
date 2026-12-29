using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace IcsDesktopSetup
{
    public partial class MainForm : Form
    {
        private static readonly Color PageBack = Color.FromArgb(243, 245, 249);
        private static readonly Color CardBack = Color.White;
        private static readonly Color BorderColor = Color.FromArgb(226, 232, 240);
        private static readonly Color TextDark = Color.FromArgb(15, 23, 42);
        private static readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        private static readonly Color Primary = Color.FromArgb(37, 99, 235);
        private static readonly Color PrimaryDark = Color.FromArgb(29, 78, 216);

        private readonly TextBox _txtSource = new TextBox();
        private readonly TextBox _txtTarget = new TextBox();
        private readonly Label _lblDetected = new Label();
        private readonly TableLayoutPanel _checklistRows = new TableLayoutPanel();
        private readonly Label _lblChecklistNote = new Label();
        private readonly Panel _logCard = new Panel();
        private readonly TextBox _txtLog = new TextBox();
        private readonly ProgressBar _progress = new ProgressBar();
        private readonly Label _lblSummary = new Label();
        private readonly Button _btnInstall = new Button();
        private readonly Button _btnCancel = new Button();
        private readonly CheckBox _chkDesktop = new CheckBox();
        private readonly CheckBox _chkStartMenu = new CheckBox();
        private readonly CheckBox _chkRegister = new CheckBox();
        private readonly CheckBox _chkPrereq = new CheckBox();
        private readonly CheckBox _chkLaunch = new CheckBox();
        private readonly CheckBox _chkPin = new CheckBox();
        private TableLayoutPanel _leftColumn = new TableLayoutPanel();

        private SourceAppInfo? _sourceInfo;
        private PrerequisiteProbe? _probe;
        private List<RequirementItem> _items = new List<RequirementItem>();
        private CancellationTokenSource? _cts;
        private bool _installing;
        private bool _targetWasSuggested;
        private string? _officeFolder;

        public MainForm()
        {
            InitializeComponent();
            BuildUi();
            RefreshChecklist();
            UpdateSummary();
        }

        public void ApplyStartupPaths(string? sourceFolder, string? targetFolder)
        {
            if (!string.IsNullOrWhiteSpace(sourceFolder))
            {
                LoadSourceFolder(sourceFolder!, true);
            }

            if (!string.IsNullOrWhiteSpace(targetFolder))
            {
                _txtTarget.Text = targetFolder!;
                _targetWasSuggested = false;
            }
        }

        private void BuildUi()
        {
            SuspendLayout();

            Text = "ICS Desktop Setup — تثبيت برنامج";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1040, 660);
            ClientSize = new Size(1180, 720);
            BackColor = PageBack;
            Font = new Font("Segoe UI", 9F);
            RightToLeft = RightToLeft.Yes;

            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = PageBack
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 84F));

            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(BuildContent(), 0, 1);
            root.Controls.Add(BuildFooter(), 0, 2);

            Controls.Add(root);
            DisableMirroring(root);

            FormClosing += MainForm_FormClosing;

            ResumeLayout(true);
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

        private Control BuildHeader()
        {
            Panel header = new Panel { Dock = DockStyle.Fill, BackColor = CardBack };
            Panel bottomBorder = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = BorderColor };

            Label title = new Label
            {
                Dock = DockStyle.Right,
                Width = 460,
                Text = "ICS Desktop Setup — تثبيت برنامج",
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = TextDark
            };

            Panel badge = new Panel
            {
                Size = new Size(46, 28),
                Location = new Point(20, 14),
                BackColor = Primary
            };

            Label badgeText = new Label
            {
                Dock = DockStyle.Fill,
                Text = "ICS",
                TextAlign = ContentAlignment.MiddleCenter,
                RightToLeft = RightToLeft.No,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            badge.Controls.Add(badgeText);

            header.Controls.Add(title);
            header.Controls.Add(badge);
            header.Controls.Add(bottomBorder);
            return header;
        }

        private Control BuildContent()
        {
            TableLayoutPanel content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = PageBack,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(20, 18, 20, 14)
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 430F));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            content.Controls.Add(BuildLeftColumn(), 0, 0);
            content.Controls.Add(BuildMainColumn(), 1, 0);
            return content;
        }

        private Control BuildLeftColumn()
        {
            _leftColumn = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = PageBack,
                Margin = new Padding(0, 0, 14, 0)
            };
            _leftColumn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _leftColumn.RowStyles.Add(new RowStyle(SizeType.Absolute, 252F));
            _leftColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            _leftColumn.Controls.Add(BuildChecklistCard(), 0, 0);
            _leftColumn.Controls.Add(BuildLogCard(), 0, 1);
            return _leftColumn;
        }

        private Control BuildChecklistCard()
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = CardBack,
                Padding = new Padding(16, 12, 16, 12),
                Margin = new Padding(0, 0, 0, 12)
            };

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F));

            Label title = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Text = "المتطلبات — فحص مباشر",
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = TextDark
            };

            _checklistRows.Dock = DockStyle.Fill;
            _checklistRows.ColumnCount = 1;
            _checklistRows.RowCount = 0;
            _checklistRows.AutoScroll = true;
            _checklistRows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            _lblChecklistNote.Dock = DockStyle.Fill;
            _lblChecklistNote.AutoSize = false;
            _lblChecklistNote.TextAlign = ContentAlignment.MiddleRight;
            _lblChecklistNote.RightToLeft = RightToLeft.No;
            _lblChecklistNote.Font = new Font("Segoe UI", 8.5F);
            _lblChecklistNote.ForeColor = TextMuted;
            _lblChecklistNote.BackColor = Color.FromArgb(248, 250, 252);
            _lblChecklistNote.Padding = new Padding(8);
            _lblChecklistNote.Text = string.Empty;

            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(_checklistRows, 0, 1);
            layout.Controls.Add(_lblChecklistNote, 0, 2);

            card.Controls.Add(layout);
            return card;
        }

        private Control BuildLogCard()
        {
            _logCard.Dock = DockStyle.Fill;
            _logCard.BackColor = CardBack;
            _logCard.Padding = new Padding(12, 10, 12, 12);
            _logCard.Margin = new Padding(0, 0, 0, 0);
            _logCard.Visible = false;

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Label title = new Label
            {
                Dock = DockStyle.Fill,
                Text = "سجل التثبيت",
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = TextDark
            };

            _txtLog.Dock = DockStyle.Fill;
            _txtLog.Multiline = true;
            _txtLog.ReadOnly = true;
            _txtLog.ScrollBars = ScrollBars.Vertical;
            _txtLog.BorderStyle = BorderStyle.FixedSingle;
            _txtLog.BackColor = Color.FromArgb(248, 250, 252);
            _txtLog.Font = new Font("Segoe UI", 8.5F);
            _txtLog.RightToLeft = RightToLeft.No;

            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(_txtLog, 0, 1);
            _logCard.Controls.Add(layout);
            return _logCard;
        }

        private Control BuildMainColumn()
        {
            TableLayoutPanel main = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = PageBack,
                Margin = new Padding(0)
            };
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, 190F));
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Label title = new Label
            {
                Dock = DockStyle.Fill,
                Text = "تثبيت برنامج VB6",
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = TextDark
            };

            Label subtitle = new Label
            {
                Dock = DockStyle.Fill,
                Text = "اختار مجلد البرنامج ومكان التثبيت، راجع المتطلبات، وبعدها اضغط ابدأ التثبيت.",
                TextAlign = ContentAlignment.TopRight,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = TextMuted
            };

            main.Controls.Add(title, 0, 0);
            main.Controls.Add(subtitle, 0, 1);
            main.Controls.Add(BuildFieldsCard(), 0, 2);
            main.Controls.Add(BuildOptionsCard(), 0, 3);
            return main;
        }

        private Control BuildFieldsCard()
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = CardBack,
                Padding = new Padding(18, 12, 18, 12),
                Margin = new Padding(0, 0, 0, 12)
            };

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Label sourceLabel = MakeFieldLabel("مجلد البرنامج (الملفات المبنية)");
            layout.Controls.Add(sourceLabel, 0, 0);
            layout.SetColumnSpan(sourceLabel, 2);

            Button browseSource = MakeSecondaryButton("استعراض...");
            browseSource.Dock = DockStyle.Fill;
            browseSource.Margin = new Padding(0, 0, 8, 0);
            browseSource.Click += BrowseSource_Click;
            layout.Controls.Add(browseSource, 0, 1);

            _txtSource.Dock = DockStyle.Fill;
            StyleTextBox(_txtSource);
            layout.Controls.Add(_txtSource, 1, 1);

            Label targetLabel = MakeFieldLabel("مكان التثبيت");
            layout.Controls.Add(targetLabel, 0, 2);
            layout.SetColumnSpan(targetLabel, 2);

            Button browseTarget = MakeSecondaryButton("استعراض...");
            browseTarget.Dock = DockStyle.Fill;
            browseTarget.Margin = new Padding(0, 0, 8, 0);
            browseTarget.Click += BrowseTarget_Click;
            layout.Controls.Add(browseTarget, 0, 3);

            _txtTarget.Dock = DockStyle.Fill;
            StyleTextBox(_txtTarget);
            layout.Controls.Add(_txtTarget, 1, 3);

            _lblDetected.Dock = DockStyle.Fill;
            _lblDetected.TextAlign = ContentAlignment.BottomRight;
            _lblDetected.RightToLeft = RightToLeft.No;
            _lblDetected.Font = new Font("Segoe UI", 8.5F);
            _lblDetected.ForeColor = TextMuted;
            _lblDetected.Text = "لسه ما اختارتش مجلد البرنامج.";
            layout.Controls.Add(_lblDetected, 0, 4);
            layout.SetColumnSpan(_lblDetected, 2);

            card.Controls.Add(layout);
            return card;
        }

        private Control BuildOptionsCard()
        {
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = CardBack,
                Padding = new Padding(18, 12, 18, 12),
                Margin = new Padding(0)
            };

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 4
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Label title = new Label
            {
                Dock = DockStyle.Fill,
                Text = "خيارات التثبيت",
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = TextDark
            };
            layout.Controls.Add(title, 0, 0);
            layout.SetColumnSpan(title, 3);

            MakeCheckBox(_chkDesktop, "شورت كت على الديسكتوب", true);
            MakeCheckBox(_chkStartMenu, "شورت كت في Start Menu", true);
            MakeCheckBox(_chkRegister, "تسجيل OCX / DLL بـ regsvr32", true);
            MakeCheckBox(_chkPrereq, "تثبيت المتطلبات الناقصة بصامت", true);
            MakeCheckBox(_chkLaunch, "فتح البرنامج بعد التثبيت", false);
            MakeCheckBox(_chkPin, "اختصار في شريط المهام", true);

            CheckBox[] boxes = { _chkDesktop, _chkStartMenu, _chkRegister, _chkPrereq, _chkLaunch, _chkPin };
            for (int index = 0; index < boxes.Length; index++)
            {
                int column = 2 - (index % 3);
                int row = 1 + (index / 3);
                layout.Controls.Add(boxes[index], column, row);
            }

            Label hint = new Label
            {
                Dock = DockStyle.Fill,
                Text = "الفحص بيتم من الريجستري قبل أي تعديل على الجهاز، ومفيش أي كتابة إلا بعد ما تضغط ابدأ التثبيت.",
                TextAlign = ContentAlignment.BottomRight,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = TextMuted
            };
            layout.Controls.Add(hint, 0, 3);
            layout.SetColumnSpan(hint, 3);

            card.Controls.Add(layout);
            return card;
        }

        private Control BuildFooter()
        {
            Panel footer = new Panel { Dock = DockStyle.Fill, BackColor = CardBack };
            Panel topBorder = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = BorderColor };

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 2,
                Padding = new Padding(20, 10, 20, 10)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 236F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 8F));

            _lblSummary.Dock = DockStyle.Fill;
            _lblSummary.TextAlign = ContentAlignment.MiddleLeft;
            _lblSummary.RightToLeft = RightToLeft.No;
            _lblSummary.Font = new Font("Segoe UI", 9F);
            _lblSummary.ForeColor = TextMuted;
            _lblSummary.Text = string.Empty;
            layout.Controls.Add(_lblSummary, 0, 0);

            _btnCancel.Text = "إلغاء";
            _btnCancel.Dock = DockStyle.Fill;
            _btnCancel.Margin = new Padding(8, 4, 0, 4);
            StyleSecondaryButton(_btnCancel);
            _btnCancel.Click += BtnCancel_Click;
            layout.Controls.Add(_btnCancel, 1, 0);

            _btnInstall.Text = "ابدأ التثبيت";
            _btnInstall.Dock = DockStyle.Fill;
            _btnInstall.Margin = new Padding(12, 0, 0, 0);
            StylePrimaryButton(_btnInstall);
            _btnInstall.Click += BtnInstall_Click;
            layout.Controls.Add(_btnInstall, 2, 0);

            _progress.Dock = DockStyle.Fill;
            _progress.Visible = false;
            _progress.Style = ProgressBarStyle.Continuous;
            _progress.Maximum = 100;
            layout.Controls.Add(_progress, 0, 1);
            layout.SetColumnSpan(_progress, 3);

            footer.Controls.Add(layout);
            footer.Controls.Add(topBorder);
            return footer;
        }

        private Label MakeFieldLabel(string text)
        {
            return new Label
            {
                Dock = DockStyle.Fill,
                Text = text,
                TextAlign = ContentAlignment.BottomRight,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = TextMuted
            };
        }

        private void StyleTextBox(TextBox textBox)
        {
            textBox.BorderStyle = BorderStyle.FixedSingle;
            textBox.Font = new Font("Segoe UI", 9.5F);
            textBox.RightToLeft = RightToLeft.No;
            textBox.Margin = new Padding(0, 3, 0, 3);
        }

        private Button MakeSecondaryButton(string text)
        {
            Button button = new Button { Text = text };
            StyleSecondaryButton(button);
            return button;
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

        private void StylePrimaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = Primary;
            button.ForeColor = Color.White;
            button.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
        }

        private void MakeCheckBox(CheckBox checkBox, string text, bool isChecked)
        {
            checkBox.Text = text;
            checkBox.Checked = isChecked;
            checkBox.Dock = DockStyle.Fill;
            checkBox.TextAlign = ContentAlignment.MiddleRight;
            checkBox.RightToLeft = RightToLeft.No;
            checkBox.Font = new Font("Segoe UI", 9F);
            checkBox.ForeColor = TextDark;
            checkBox.CheckedChanged += Option_CheckedChanged;
        }

        private void Option_CheckedChanged(object? sender, EventArgs e)
        {
            RefreshChecklist();
        }

        private void RefreshChecklist()
        {
            _checklistRows.SuspendLayout();
            _checklistRows.Controls.Clear();
            _checklistRows.RowStyles.Clear();
            _checklistRows.RowCount = 0;

            if (_probe == null)
            {
                _items = new List<RequirementItem>();
                Label placeholder = new Label
                {
                    Dock = DockStyle.Fill,
                    Text = "اختار مجلد البرنامج عشان الفحص يبدأ.",
                    TextAlign = ContentAlignment.MiddleRight,
                    RightToLeft = RightToLeft.No,
                    ForeColor = TextMuted,
                    Font = new Font("Segoe UI", 9F)
                };

                _checklistRows.RowCount = 1;
                _checklistRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
                _checklistRows.Controls.Add(placeholder, 0, 0);

                _lblChecklistNote.BackColor = Color.FromArgb(248, 250, 252);
                _lblChecklistNote.ForeColor = TextMuted;
                _lblChecklistNote.Text = "الفحص بيشوف VB6 Runtime و ADO و Office و Access Engine و Crystal، وبيعتبر Office و Crystal مطلوبين بس لو البرنامج فيهم ملفات محتاجة لهم.";
                _checklistRows.ResumeLayout();
                UpdateSummary();
                return;
            }

            _items = PrerequisiteChecker.BuildItems(_probe, _chkPrereq.Checked);

            int index = 0;
            foreach (RequirementItem item in _items)
            {
                _checklistRows.RowCount = index + 1;
                _checklistRows.RowStyles.Add(new RowStyle(SizeType.Absolute, item.Key == "office" ? 94F : 60F));
                _checklistRows.Controls.Add(BuildRequirementRow(item), 0, index);
                index++;
            }

            ApplyChecklistNote(_items);
            _checklistRows.ResumeLayout();
            UpdateSummary();
        }

        private Control BuildRequirementRow(RequirementItem item)
        {
            bool hasOfficeButton = item.Key == "office";
            int rowCount = hasOfficeButton ? 3 : 2;

            TableLayoutPanel row = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = CardBack,
                ColumnCount = 2,
                RowCount = rowCount,
                Margin = new Padding(0, 0, 0, 6),
                Padding = new Padding(0)
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84F));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            row.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            row.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));

            if (hasOfficeButton)
            {
                row.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            }

            Label chip = new Label
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                TextAlign = ContentAlignment.MiddleCenter,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Text = ChipText(item.State)
            };
            ApplyChipColors(chip, item.State);

            Label title = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Margin = new Padding(6, 0, 0, 0),
                Text = item.Title,
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = TextDark
            };

            Label detail = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Margin = new Padding(6, 0, 0, 0),
                Text = item.Detail,
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.No,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = TextMuted,
                AutoEllipsis = true
            };

            row.Controls.Add(chip, 0, 0);
            row.Controls.Add(title, 1, 0);
            row.Controls.Add(detail, 1, 1);

            if (hasOfficeButton)
            {
                Panel buttonHost = new Panel
                {
                    Dock = DockStyle.Fill,
                    Height = 34,
                    Margin = new Padding(6, 0, 0, 0)
                };

                Button browseOffice = new Button
                {
                    Text = "استعراض مجلد Office",
                    AutoSize = false,
                    Size = new Size(152, 26),
                    Anchor = AnchorStyles.Left | AnchorStyles.Top,
                    Location = new Point(0, 4)
                };
                StyleSecondaryButton(browseOffice);
                browseOffice.Font = new Font("Segoe UI", 8.5F);
                browseOffice.Click += OfficeBrowse_Click;
                buttonHost.Controls.Add(browseOffice);

                row.Controls.Add(buttonHost, 0, 2);
                row.SetColumnSpan(buttonHost, 2);
            }

            return row;
        }

        private static string ChipText(RequirementState state)
        {
            switch (state)
            {
                case RequirementState.Installed:
                    return "متثبت";
                case RequirementState.WillInstall:
                    return "هيتثبت";
                case RequirementState.Missing:
                    return "ناقص";
                default:
                    return "غير مطلوب";
            }
        }

        private static void ApplyChipColors(Label chip, RequirementState state)
        {
            switch (state)
            {
                case RequirementState.Installed:
                    chip.BackColor = Color.FromArgb(220, 252, 231);
                    chip.ForeColor = Color.FromArgb(22, 101, 52);
                    break;
                case RequirementState.WillInstall:
                    chip.BackColor = Color.FromArgb(254, 243, 199);
                    chip.ForeColor = Color.FromArgb(146, 64, 14);
                    break;
                case RequirementState.Missing:
                    chip.BackColor = Color.FromArgb(254, 226, 226);
                    chip.ForeColor = Color.FromArgb(153, 27, 27);
                    break;
                default:
                    chip.BackColor = Color.FromArgb(241, 245, 249);
                    chip.ForeColor = TextMuted;
                    break;
            }
        }

        private void ApplyChecklistNote(List<RequirementItem> items)
        {
            List<RequirementItem> willInstall = items.Where(item => item.State == RequirementState.WillInstall).ToList();
            List<RequirementItem> missing = items.Where(item => item.State == RequirementState.Missing).ToList();

            if (willInstall.Count > 0)
            {
                _lblChecklistNote.BackColor = Color.FromArgb(255, 251, 235);
                _lblChecklistNote.ForeColor = Color.FromArgb(146, 64, 14);
                _lblChecklistNote.Text = willInstall[0].Title + " ناقص وهيتثبت بصامت من Office\\install.xml. التثبيت محتاج مفتاح ترخيص على كل جهاز.";
                return;
            }

            if (missing.Count > 0)
            {
                _lblChecklistNote.BackColor = Color.FromArgb(254, 242, 242);
                _lblChecklistNote.ForeColor = Color.FromArgb(153, 27, 27);
                _lblChecklistNote.Text = string.Join("، ", missing.Select(item => item.Title).ToArray()) + " ناقص ومحتاج ملف التثبيت بتاعه جنب السيتاب.";
                return;
            }

            _lblChecklistNote.BackColor = Color.FromArgb(240, 253, 244);
            _lblChecklistNote.ForeColor = Color.FromArgb(22, 101, 52);
            _lblChecklistNote.Text = "كل المتطلبات اللي البرنامج محتاجها موجودة على الجهاز.";
        }

        private void UpdateSummary()
        {
            if (_sourceInfo == null)
            {
                _lblSummary.Text = "اختار مجلد البرنامج عشان الفحص يبدأ.";
                return;
            }

            int willInstall = _items.Count(item => item.State == RequirementState.WillInstall);
            string requirements;
            if (willInstall == 0)
            {
                requirements = "كل المتطلبات موجودة";
            }
            else if (willInstall == 1)
            {
                requirements = "متطلب واحد هيتثبت";
            }
            else
            {
                requirements = willInstall.ToString() + " متطلبات هتتثبت";
            }

            _lblSummary.Text = requirements + " · " + _sourceInfo.FileCount.ToString() + " ملف (" + _sourceInfo.SizeText + ")";
        }

        private async void LoadSourceFolder(string folder, bool synchronous = false)
        {
            try
            {
                SourceAppInfo info = SourceAnalyzer.Analyze(folder);
                _sourceInfo = info;
                _txtSource.Text = folder;
                _lblDetected.Text = info.Summary;

                if (_targetWasSuggested || string.IsNullOrWhiteSpace(_txtTarget.Text))
                {
                    _txtTarget.Text = info.SuggestedTarget;
                    _targetWasSuggested = true;
                }

                if (synchronous)
                {
                    _probe = PrerequisiteChecker.Probe();
                    RefreshChecklist();
                    return;
                }

                _lblDetected.Text = info.Summary + " — جاري فحص المتطلبات...";
                PrerequisiteProbe probe = await Task.Run(() => PrerequisiteChecker.Probe());
                _probe = probe;
                _lblDetected.Text = info.Summary;
                RefreshChecklist();
            }
            catch (Exception ex)
            {
                _sourceInfo = null;
                _probe = null;
                _lblDetected.Text = "مقدرتش أقرا المجلد: " + ex.Message;
                RefreshChecklist();
            }
        }

        private void BrowseSource_Click(object? sender, EventArgs e)
        {
            using FolderBrowserDialog dialog = new FolderBrowserDialog
            {
                Description = "اختار مجلد البرنامج المبني (اللي فيه الـ EXE)",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = false
            };

            if (dialog.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.SelectedPath))
            {
                LoadSourceFolder(dialog.SelectedPath);
            }
        }

        private void OfficeBrowse_Click(object? sender, EventArgs e)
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

            string folder = dialog.SelectedPath;
            if (!File.Exists(Path.Combine(folder, "setup.exe")) || !File.Exists(Path.Combine(folder, "install.xml")))
            {
                ShowWarning("المجلد لازم يكون فيه setup.exe و install.xml.");
                return;
            }

            SetOfficeFolder(folder);
        }

        private void BrowseTarget_Click(object? sender, EventArgs e)
        {
            using FolderBrowserDialog dialog = new FolderBrowserDialog
            {
                Description = "اختار مكان التثبيت",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = true
            };

            if (dialog.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.SelectedPath))
            {
                _txtTarget.Text = dialog.SelectedPath;
                _targetWasSuggested = false;
            }
        }

        private async void BtnInstall_Click(object? sender, EventArgs e)
        {
            if (_installing)
            {
                return;
            }

            if (!ValidatePaths())
            {
                return;
            }

            if (!Elevation.IsElevated())
            {
                RelaunchElevated();
                return;
            }

            await RunInstallAsync();
        }

        public async void StartInstallFromArguments()
        {
            if (!ValidatePaths())
            {
                return;
            }

            await RunInstallAsync();
        }

        public void SetOfficeFolder(string? folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                return;
            }

            _officeFolder = folder;
            if (_probe != null)
            {
                _probe.OfficeFolder = true;
                _probe.OfficeCustomFolder = folder;
                RefreshChecklist();
            }
        }

        public void ApplyOptions(InstallOptions options)
        {
            _chkDesktop.Checked = options.DesktopShortcut;
            _chkStartMenu.Checked = options.StartMenuShortcut;
            _chkRegister.Checked = options.RegisterComponents;
            _chkPrereq.Checked = options.InstallMissingPrerequisites;
            _chkLaunch.Checked = options.LaunchAfterInstall;
            _chkPin.Checked = options.PinToTaskbar;
        }

        private bool ValidatePaths()
        {
            string source = _txtSource.Text.Trim();
            string target = _txtTarget.Text.Trim();

            if (!Directory.Exists(source))
            {
                ShowWarning("مجلد البرنامج مش موجود. اختار المجلد اللي فيه الملفات المبنية.");
                return false;
            }

            if (target.Length == 0)
            {
                ShowWarning("اختار مكان التثبيت الأول.");
                return false;
            }

            if (target.StartsWith(source, StringComparison.OrdinalIgnoreCase))
            {
                ShowWarning("مكان التثبيت جوه مجلد البرنامج نفسه. اختار مكان تاني.");
                return false;
            }

            return true;
        }

        private InstallOptions CollectOptions()
        {
            return new InstallOptions
            {
                DesktopShortcut = _chkDesktop.Checked,
                StartMenuShortcut = _chkStartMenu.Checked,
                RegisterComponents = _chkRegister.Checked,
                InstallMissingPrerequisites = _chkPrereq.Checked,
                LaunchAfterInstall = _chkLaunch.Checked,
                PinToTaskbar = _chkPin.Checked,
                OfficeFolderPath = _officeFolder
            };
        }

        private void RelaunchElevated()
        {
            string arguments =
                "--elevated-install --source " + Quote(_txtSource.Text.Trim()) +
                " --target " + Quote(_txtTarget.Text.Trim()) +
                " --options " + Quote(CollectOptions().ToArgument()) +
                (string.IsNullOrWhiteSpace(_officeFolder) ? string.Empty : " --office " + Quote(_officeFolder!));

            string error;
            if (Elevation.TryRelaunch(arguments, out error))
            {
                Close();
                return;
            }

            ShowWarning("مقدرتش أبدأ التثبيت بصلاحيات مسؤول: " + error + "\n\nكل حاجة زي ما هي على الشاشة، ولو عايز تجرب تاني اضغط ابدأ التثبيت.");
        }

        private static string Quote(string value)
        {
            return "\"" + value + "\"";
        }

        private async Task RunInstallAsync()
        {
            string source = _txtSource.Text.Trim();
            string target = _txtTarget.Text.Trim();

            if (_probe == null)
            {
                _probe = await Task.Run(() => PrerequisiteChecker.Probe());
                RefreshChecklist();
            }

            InstallOptions options = CollectOptions();

            _installing = true;
            _cts = new CancellationTokenSource();
            SetInstallingUi(true);
            _txtLog.Clear();
            AppendLog("بدء التثبيت.");
            AppendLog("المصدر: " + source);
            AppendLog("مكان التثبيت: " + target);

            IProgress<string> log = new Progress<string>(AppendLog);
            IProgress<int> progress = new Progress<int>(value =>
            {
                int safe = value < 0 ? 0 : (value > 100 ? 100 : value);
                _progress.Value = safe;
            });

            try
            {
                InstallResult result = await InstallEngine.RunAsync(source, target, options, _items, log, progress, _cts.Token);

                if (result.Warnings.Count > 0)
                {
                    AppendLog("خلص التثبيت مع " + result.Warnings.Count.ToString() + " تحذير.");
                }
                else
                {
                    AppendLog("خلص التثبيت بنجاح.");
                }

                AppendLog("ملفات: " + result.FilesCopied.ToString() + " · مكونات مسجلة: " + result.ComponentsRegistered.ToString() + " · فشل: " + result.ComponentsFailed.ToString());

                MessageBox.Show(
                    result.Warnings.Count > 0 ? "خلص التثبيت، بس فيه تحذيرات في السجل." : "تم تثبيت البرنامج بنجاح.",
                    "ICS Desktop Setup",
                    MessageBoxButtons.OK,
                    result.Warnings.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information,
                    MessageBoxDefaultButton.Button1,
                    MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
            }
            catch (OperationCanceledException)
            {
                AppendLog("اتلغى التثبيت.");
            }
            catch (Exception ex)
            {
                AppendLog("خطأ: " + ex.Message);
                ShowError("التثبيت وقف: " + ex.Message);
            }
            finally
            {
                _installing = false;
                _cts?.Dispose();
                _cts = null;
                SetInstallingUi(false);
            }
        }

        private void BtnCancel_Click(object? sender, EventArgs e)
        {
            if (_installing)
            {
                _cts?.Cancel();
                AppendLog("جاري الإلغاء...");
                return;
            }

            Close();
        }

        private void SetInstallingUi(bool installing)
        {
            _btnInstall.Enabled = !installing;
            _btnInstall.Text = installing ? "جاري التثبيت..." : "ابدأ التثبيت";
            _btnCancel.Text = installing ? "إلغاء التثبيت" : "إلغاء";
            _txtSource.Enabled = !installing;
            _txtTarget.Enabled = !installing;
            _chkDesktop.Enabled = !installing;
            _chkStartMenu.Enabled = !installing;
            _chkRegister.Enabled = !installing;
            _chkPrereq.Enabled = !installing;
            _chkLaunch.Enabled = !installing;
            _chkPin.Enabled = !installing;

            if (installing)
            {
                _progress.Value = 0;
                _progress.Visible = true;
                _leftColumn.RowStyles[0] = new RowStyle(SizeType.Absolute, 252F);
                _leftColumn.RowStyles[1] = new RowStyle(SizeType.Percent, 100F);
                _logCard.Visible = true;
            }
        }

        private void AppendLog(string message)
        {
            _txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + message + Environment.NewLine);
        }

        private void ShowWarning(string message)
        {
            MessageBox.Show(
                message,
                "ICS Desktop Setup",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button1,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        private void ShowError(string message)
        {
            MessageBox.Show(
                message,
                "ICS Desktop Setup",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error,
                MessageBoxDefaultButton.Button1,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (!_installing)
            {
                return;
            }

            DialogResult answer = MessageBox.Show(
                "التثبيت شغال. تحب تلغي العملية وتقفل؟",
                "ICS Desktop Setup",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2,
                MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);

            if (answer != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }

            _cts?.Cancel();
        }
    }
}
