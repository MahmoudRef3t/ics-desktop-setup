using System;
using System.Collections.Generic;
using System.Diagnostics;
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
        private static readonly Color PageBack = ColorTranslator.FromHtml("#F6F7FB");
        private static readonly Color SurfaceBack = Color.White;
        private static readonly Color BorderLine = ColorTranslator.FromHtml("#E5E7EB");
        private static readonly Color HairLine = ColorTranslator.FromHtml("#EEF1F5");
        private static readonly Color TextDark = ColorTranslator.FromHtml("#0F172A");
        private static readonly Color TextMuted = ColorTranslator.FromHtml("#64748B");
        private static readonly Color Primary = ColorTranslator.FromHtml("#4F46E5");
        private static readonly Color PrimaryText = Color.White;
        private static readonly Color DisabledBack = Color.FromArgb(229, 231, 235);
        private static readonly Color DisabledText = ColorTranslator.FromHtml("#94A3B8");

        private static readonly Color InstalledPillBack = ColorTranslator.FromHtml("#DCFCE7");
        private static readonly Color InstalledPillText = ColorTranslator.FromHtml("#15803D");
        private static readonly Color InstalledCircle = ColorTranslator.FromHtml("#16A34A");
        private static readonly Color MissingPillBack = ColorTranslator.FromHtml("#FEF3C7");
        private static readonly Color MissingPillText = ColorTranslator.FromHtml("#B45309");
        private static readonly Color MissingCircle = ColorTranslator.FromHtml("#D97706");
        private static readonly Color PathColor = ColorTranslator.FromHtml("#2563EB");
        private static readonly Color NoteColor = ColorTranslator.FromHtml("#94A3B8");
        private static readonly Color ChipBack = ColorTranslator.FromHtml("#F1F5F9");
        private static readonly Color QuietText = ColorTranslator.FromHtml("#475569");
        private static readonly Color UnknownPillBack = ColorTranslator.FromHtml("#E2E8F0");
        private static readonly Color UnknownPillText = ColorTranslator.FromHtml("#475569");
        private static readonly Color UnknownCircle = ColorTranslator.FromHtml("#94A3B8");

        private Font HeaderFont = new Font("Segoe UI Semibold", 15F, FontStyle.Regular, GraphicsUnit.Pixel);
        private Font CountFont = new Font("Segoe UI", 10.5F, FontStyle.Regular, GraphicsUnit.Pixel);
        private Font SubtitleFont = new Font("Segoe UI", 11F, FontStyle.Regular, GraphicsUnit.Pixel);
        private Font NameFont = new Font("Segoe UI Semibold", 12.5F, FontStyle.Regular, GraphicsUnit.Pixel);
        private Font EvidenceFont = new Font("Segoe UI", 10.5F, FontStyle.Regular, GraphicsUnit.Pixel);
        private Font LinkFont = new Font("Segoe UI", 11F, FontStyle.Regular, GraphicsUnit.Pixel);
        private Font LinkHoverFont = new Font("Segoe UI", 11F, FontStyle.Underline, GraphicsUnit.Pixel);
        private Font PillFont = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Pixel);
        private Font ButtonFont = new Font("Segoe UI Semibold", 12F, FontStyle.Regular, GraphicsUnit.Pixel);
        private Font QuietFont = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Pixel);

        private int _clientWidth = 900;
        private float _layoutScale = 1F;
        private float _fontScale = 1F;
        private int Margin;
        private int SurfaceLeft;
        private int SurfaceTop;
        private int SurfaceWidth;
        private int HeaderHeight;
        private int GlyphSize;
        private int TextRight;
        private int RowTextWidth;
        private int MinRowHeight;

        public static bool DemoLong { get; set; }

        public static bool DemoDpi { get; set; }

        private sealed class Anim
        {
            public double Delay;
            public double Duration;
            public double Elapsed;
            public Action<double> Apply = _ => { };
            public Action? Done;
        }

        private readonly Panel _surface = new Panel();
        private readonly Label _countLabel = new Label();
        private Label _headerTitle = new Label();
        private readonly ProgressBar _spinner = new ProgressBar();
        private readonly Panel _headerLine = new Panel();
        private readonly Panel _rowLine = new Panel();
        private readonly Label _subtitleLabel = new Label();
        private readonly Label[] _names = new Label[2];
        private readonly Label[] _evidences = new Label[2];
        private readonly Label[] _notes = new Label[2];
        private readonly Label[] _pills = new Label[2];
        private readonly Label[] _glyphs = new Label[2];

        private readonly Color[] _pillBackBase = new Color[2];
        private readonly Color[] _pillForeBase = new Color[2];
        private readonly Color[] _glyphBackBase = new Color[2];
        private readonly Color[] _glyphForeBase = new Color[2];
        private readonly Color[] _pillBackPrev = new Color[2];
        private readonly Color[] _pillForePrev = new Color[2];
        private readonly Color[] _glyphBackPrev = new Color[2];
        private readonly Color[] _glyphForePrev = new Color[2];
        private readonly double[] _colorT = new double[2];
        private readonly bool[] _hasState = new bool[2];
        private readonly double[] _rowFade = { 1, 1 };
        private readonly double[] _rowSlide = { 0, 0 };
        private readonly double[] _glyphScale = { 1, 1 };
        private readonly int[] _rowHeight = new int[2];
        private readonly int[] _nameLeft = new int[2];
        private readonly int[] _nameTop = new int[2];
        private readonly int[] _evidenceTop = new int[2];
        private readonly int[] _noteTop = new int[2];
        private readonly int[] _pillTop = new int[2];
        private readonly int[] _glyphTop = new int[2];
        private readonly int[] _glyphLeft = new int[2];
        private readonly int[] _pillW = new int[2];
        private readonly int[] _pillH = new int[2];
        private readonly int[] _glyphS = new int[2];
        private readonly string[] _glyphChar = { string.Empty, string.Empty };
        private readonly Color[] _lastPillFill = { Color.Empty, Color.Empty };
        private readonly Color[] _lastGlyphFill = { Color.Empty, Color.Empty };

        private readonly List<Anim> _anims = new List<Anim>();
        private readonly System.Windows.Forms.Timer _animTimer = new System.Windows.Forms.Timer { Interval = 15 };

        private readonly TextBox _log = new TextBox();
        private readonly Label _installButton = new Label();
        private readonly Label _refreshButton = new Label();

        private List<CheckResult> _results = new List<CheckResult>();
        private CancellationTokenSource? _cts;
        private string? _officeFolder;
        private bool _installing;
        private bool _checking;
        private bool _canInstall;

        public MainForm()
        {
            InitializeComponent();
            BuildUi();

            _animTimer.Tick += AnimTimer_Tick;

            _results = OfficeCheck.Run();
            FillRow(0, _results[0]);
            FillRow(1, _results[1]);
            UpdateState();
            StartEntrance();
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

        private int S(int value)
        {
            return (int)Math.Round(value * _layoutScale);
        }

        private void BuildUi()
        {
            SuspendLayout();

            _layoutScale = (DeviceDpi / 96F) * (DemoDpi ? 1.5F : 1F);
            _fontScale = DemoDpi ? 1.5F : 1F;

            Margin = S(20);
            SurfaceLeft = S(24);
            SurfaceTop = S(20);
            HeaderHeight = S(72);

            // Never open wider or taller than the screen it has to live on.
            Rectangle workArea = Screen.PrimaryScreen != null
                ? Screen.PrimaryScreen.WorkingArea
                : new Rectangle(0, 0, 1920, 1080);
            int maxWidth = workArea.Width - S(80);
            int maxHeight = workArea.Height - S(80);
            int desiredWidth = S(660);
            if (desiredWidth < S(560))
            {
                desiredWidth = S(560);
            }

            if (maxWidth > S(320) && desiredWidth > maxWidth)
            {
                desiredWidth = maxWidth;
            }

            _clientWidth = desiredWidth;
            SurfaceWidth = _clientWidth - (2 * Margin);
            GlyphSize = S(22);
            TextRight = SurfaceWidth - S(68);
            RowTextWidth = SurfaceWidth - Margin - S(68);
            MinRowHeight = S(72);

            if (_fontScale != 1F)
            {
                HeaderFont = new Font("Segoe UI Semibold", 15F * _fontScale, FontStyle.Regular, GraphicsUnit.Pixel);
                CountFont = new Font("Segoe UI", 10.5F * _fontScale, FontStyle.Regular, GraphicsUnit.Pixel);
                SubtitleFont = new Font("Segoe UI", 11F * _fontScale, FontStyle.Regular, GraphicsUnit.Pixel);
                NameFont = new Font("Segoe UI Semibold", 12.5F * _fontScale, FontStyle.Regular, GraphicsUnit.Pixel);
                EvidenceFont = new Font("Segoe UI", 10.5F * _fontScale, FontStyle.Regular, GraphicsUnit.Pixel);
                LinkFont = new Font("Segoe UI", 11F * _fontScale, FontStyle.Regular, GraphicsUnit.Pixel);
                LinkHoverFont = new Font("Segoe UI", 11F * _fontScale, FontStyle.Underline, GraphicsUnit.Pixel);
                PillFont = new Font("Segoe UI", 12F * _fontScale, FontStyle.Regular, GraphicsUnit.Pixel);
                ButtonFont = new Font("Segoe UI Semibold", 12F * _fontScale, FontStyle.Regular, GraphicsUnit.Pixel);
                QuietFont = new Font("Segoe UI", 12F * _fontScale, FontStyle.Regular, GraphicsUnit.Pixel);
            }

            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;

            Text = "ICS Desktop Setup - متطلبات Office";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimumSize = Size.Empty;
            MaximumSize = Size.Empty;
            ClientSize = new Size(_clientWidth, Math.Min(S(320), maxHeight));
            BackColor = PageBack;
            RightToLeft = RightToLeft.No;
            Font = CountFont;

            _surface.Location = new Point(SurfaceLeft, SurfaceTop);
            _surface.Size = new Size(SurfaceWidth, S(300));
            _surface.BackColor = PageBack;
            Controls.Add(_surface);

            Label header = new Label
            {
                AutoSize = true,
                RightToLeft = RightToLeft.Yes,
                TextAlign = ContentAlignment.MiddleRight,
                Font = HeaderFont,
                ForeColor = TextDark,
                Text = "مكوّنات Office"
            };
            _surface.Controls.Add(header);
            _headerTitle = header;

            _subtitleLabel.AutoSize = true;
            _subtitleLabel.RightToLeft = RightToLeft.Yes;
            _subtitleLabel.TextAlign = ContentAlignment.MiddleRight;
            _subtitleLabel.Font = SubtitleFont;
            _subtitleLabel.ForeColor = TextMuted;
            _subtitleLabel.Text = "اللي قوائم برامج VB6 محتاجاها";
            _surface.Controls.Add(_subtitleLabel);

            _countLabel.AutoSize = false;
            _countLabel.BackColor = ChipBack;
            _countLabel.RightToLeft = RightToLeft.Yes;
            _countLabel.TextAlign = ContentAlignment.MiddleLeft;
            _countLabel.Font = CountFont;
            _countLabel.ForeColor = TextMuted;
            _countLabel.Text = string.Empty;
            _countLabel.Location = new Point(Margin, S(20));
            _surface.Controls.Add(_countLabel);

            _spinner.Style = ProgressBarStyle.Marquee;
            _spinner.MarqueeAnimationSpeed = 30;
            _spinner.Location = new Point(Margin, S(26));
            _spinner.Size = new Size(S(130), S(8));
            _spinner.Visible = false;
            _surface.Controls.Add(_spinner);

            _headerLine.Location = new Point(0, HeaderHeight);
            _headerLine.Size = new Size(SurfaceWidth, 1);
            _headerLine.BackColor = HairLine;
            _surface.Controls.Add(_headerLine);

            BuildRow(0);
            BuildRow(1);

            _rowLine.Location = new Point(0, HeaderHeight);
            _rowLine.Size = new Size(SurfaceWidth, 1);
            _rowLine.BackColor = HairLine;
            _surface.Controls.Add(_rowLine);

            _log.Location = new Point(Margin, 252);
            _log.Size = new Size(SurfaceWidth, S(56));
            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.BorderStyle = BorderStyle.FixedSingle;
            _log.BackColor = Color.FromArgb(248, 250, 252);
            _log.Font = EvidenceFont;
            _log.Visible = false;
            Controls.Add(_log);

            _installButton.Text = "ثبّت الناقص";
            _installButton.AutoSize = false;
            _installButton.TextAlign = ContentAlignment.MiddleCenter;
            _installButton.ImageAlign = ContentAlignment.MiddleCenter;
            _installButton.ForeColor = PrimaryText;
            _installButton.Font = ButtonFont;
            _installButton.BackColor = PageBack;
            _installButton.Cursor = Cursors.Hand;
            _installButton.Click += Install_Click;
            Controls.Add(_installButton);

            _refreshButton.Text = "إعادة الفحص";
            _refreshButton.AutoSize = false;
            _refreshButton.TextAlign = ContentAlignment.MiddleCenter;
            _refreshButton.ForeColor = QuietText;
            _refreshButton.Font = QuietFont;
            _refreshButton.BackColor = PageBack;
            _refreshButton.Cursor = Cursors.Hand;
            _refreshButton.Click += (sender, e) => RefreshChecksAsync();
            Controls.Add(_refreshButton);

            LayoutBottomBar();

            ResumeLayout(true);
        }

        private void BuildRow(int index)
        {
            Label pill = new Label
            {
                AutoSize = false,
                Size = new Size(10, 10),
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                RightToLeft = RightToLeft.Yes,
                Font = PillFont,
                BackColor = SurfaceBack,
                Text = string.Empty
            };
            _surface.Controls.Add(pill);
            _pills[index] = pill;

            Label glyph = new Label
            {
                AutoSize = false,
                Size = new Size(GlyphSize, GlyphSize),
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                BackColor = SurfaceBack,
                Text = string.Empty
            };
            _surface.Controls.Add(glyph);
            _glyphs[index] = glyph;
            _glyphLeft[index] = SurfaceWidth - S(16) - GlyphSize;
            _glyphS[index] = GlyphSize;

            Label name = MakeRowLabel(NameFont, TextDark);
            _surface.Controls.Add(name);
            _names[index] = name;

            Label evidence = MakeRowLabel(LinkFont, PathColor);
            evidence.Cursor = Cursors.Hand;
            evidence.Click += Evidence_Click;
            evidence.MouseEnter += (sender, args) => { if (sender is Label l) { l.Font = LinkHoverFont; } };
            evidence.MouseLeave += (sender, e2) => { if (sender is Label l) { l.Font = LinkFont; } };
            _surface.Controls.Add(evidence);
            _evidences[index] = evidence;

            Label note = MakeRowLabel(EvidenceFont, TextMuted);
            _surface.Controls.Add(note);
            _notes[index] = note;

            _pillBackBase[index] = UnknownPillBack;
            _pillForeBase[index] = UnknownPillText;
            _glyphBackBase[index] = UnknownCircle;
            _glyphForeBase[index] = Color.White;
            _pillBackPrev[index] = UnknownPillBack;
            _pillForePrev[index] = UnknownPillText;
            _glyphBackPrev[index] = UnknownCircle;
            _glyphForePrev[index] = Color.White;
            _colorT[index] = 1;
        }

        private Label MakeRowLabel(Font font, Color color)
        {
            return new Label
            {
                AutoSize = false,
                RightToLeft = RightToLeft.No,
                TextAlign = ContentAlignment.MiddleRight,
                Font = font,
                ForeColor = color,
                Width = RowTextWidth,
                Height = 18,
                Text = string.Empty,
                UseMnemonic = false
            };
        }

        private void Evidence_Click(object? sender, EventArgs e)
        {
            if (sender is Label label && label.Tag is string path && !string.IsNullOrWhiteSpace(path))
            {
                OpenInExplorer(path);
            }
        }

        private void OpenInExplorer(string path)
        {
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
                    ShowInfo("المسار ده مش موجود على الجهاز: " + path, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                ShowInfo("مقدرتش أفتح المسار: " + ex.Message, MessageBoxIcon.Warning);
            }
        }

        private static Color Blend(Color from, Color to, double t)
        {
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            return Color.FromArgb(
                (int)Math.Round(from.R + ((to.R - from.R) * t)),
                (int)Math.Round(from.G + ((to.G - from.G) * t)),
                (int)Math.Round(from.B + ((to.B - from.B) * t)));
        }

        private static double EaseOut(double t)
        {
            double left = 1 - t;
            return 1 - (left * left * left);
        }

        private static Bitmap MakePillImage(int width, int height, Color fill)
        {
            Bitmap bitmap = new Bitmap(width, height);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int radius = height / 2;
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddArc(0, 0, radius * 2, radius * 2, 180, 90);
                    path.AddArc(width - (radius * 2) - 1, 0, radius * 2, radius * 2, 270, 90);
                    path.AddArc(width - (radius * 2) - 1, height - (radius * 2) - 1, radius * 2, radius * 2, 0, 90);
                    path.AddArc(0, height - (radius * 2) - 1, radius * 2, radius * 2, 90, 90);
                    path.CloseFigure();
                    using (Brush brush = new SolidBrush(fill))
                    {
                        graphics.FillPath(brush, path);
                    }
                }
            }

            return bitmap;
        }

        private static Bitmap MakeGlyphImage(int size, Color fill, string glyph)
        {
            Bitmap bitmap = new Bitmap(size, size);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                using (Brush brush = new SolidBrush(fill))
                {
                    graphics.FillEllipse(brush, 0, 0, size - 1, size - 1);
                }

                if (glyph == "check")
                {
                    using (Pen pen = new Pen(Color.White, Math.Max(1.6f, size * 0.09f)))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        pen.LineJoin = LineJoin.Round;
                        graphics.DrawLines(pen, new[]
                        {
                            new PointF(size * 0.28f, size * 0.52f),
                            new PointF(size * 0.44f, size * 0.68f),
                            new PointF(size * 0.73f, size * 0.33f)
                        });
                    }
                }
                else if (!string.IsNullOrEmpty(glyph))
                {
                    float fontSize = size * 0.5f;
                    using (Font font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (Brush textBrush = new SolidBrush(Color.White))
                    using (StringFormat format = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center
                    })
                    {
                        graphics.DrawString(glyph, font, textBrush, new RectangleF(0, 0, size, size), format);
                    }
                }
            }

            return bitmap;
        }

        private void RunAnim(double durationMs, double delayMs, Action<double> apply, Action? done = null)
        {
            _anims.Add(new Anim { Duration = durationMs, Delay = delayMs, Apply = apply, Done = done });
            if (!_animTimer.Enabled)
            {
                _animTimer.Start();
            }
        }

        private void AnimTimer_Tick(object? sender, EventArgs e)
        {
            for (int i = _anims.Count - 1; i >= 0; i--)
            {
                Anim anim = _anims[i];
                anim.Elapsed += _animTimer.Interval;
                double raw = (anim.Elapsed - anim.Delay) / Math.Max(1, anim.Duration);
                if (raw < 0)
                {
                    continue;
                }

                anim.Apply(EaseOut(raw > 1 ? 1 : raw));
                if (raw >= 1)
                {
                    _anims.RemoveAt(i);
                    anim.Done?.Invoke();
                }
            }

            if (_anims.Count == 0)
            {
                _animTimer.Stop();
            }
        }

        private void StartEntrance()
        {
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                _rowFade[index] = 0;
                _rowSlide[index] = 12;
                ApplyRow(index);

                RunAnim(200, i * 60, t =>
                {
                    _rowFade[index] = t;
                    _rowSlide[index] = 12 * (1 - t);
                    ApplyRow(index);
                });
            }
        }

        private void StartCheckingVisuals()
        {
            _countLabel.Visible = false;
            _spinner.Visible = true;

            for (int i = 0; i < 2; i++)
            {
                int index = i;
                double from = _rowFade[index];
                RunAnim(120, 0, t =>
                {
                    _rowFade[index] = from + ((0.6 - from) * t);
                    ApplyRow(index);
                });
            }
        }

        private void EndCheckingVisuals()
        {
            _spinner.Visible = false;
            _countLabel.Visible = true;

            for (int i = 0; i < 2; i++)
            {
                int index = i;
                double fadeFrom = _rowFade[index];
                _colorT[index] = 0;
                _glyphScale[index] = 0.6;
                ApplyRow(index);

                RunAnim(200, 0, t =>
                {
                    _colorT[index] = t;
                    _rowFade[index] = fadeFrom + ((1 - fadeFrom) * t);
                    _glyphScale[index] = 0.6 + (0.4 * t);
                    ApplyRow(index);
                }, () =>
                {
                    _colorT[index] = 1;
                    _rowFade[index] = 1;
                    _glyphScale[index] = 1;
                    ApplyRow(index);
                });
            }
        }

        private void ApplyRow(int index)
        {
            double colorT = _colorT[index];
            Color pillBack = Blend(_pillBackPrev[index], _pillBackBase[index], colorT);
            Color pillFore = Blend(_pillForePrev[index], _pillForeBase[index], colorT);
            Color circle = Blend(_glyphBackPrev[index], _glyphBackBase[index], colorT);
            double dim = 1 - _rowFade[index];

            Color pillFill = Blend(pillBack, SurfaceBack, dim);
            Color pillText = Blend(pillFore, SurfaceBack, dim);
            Color circleFill = Blend(circle, SurfaceBack, dim);

            Bitmap? existingPill = _pills[index].Image as Bitmap;
            if (pillFill != _lastPillFill[index] || existingPill == null
                || existingPill.Width != _pills[index].Width || existingPill.Height != _pills[index].Height)
            {
                Bitmap? oldPill = _pills[index].Image as Bitmap;
                _pills[index].Image = MakePillImage(_pills[index].Width, _pills[index].Height, pillFill);
                oldPill?.Dispose();
                _lastPillFill[index] = pillFill;
            }

            _pills[index].ForeColor = pillText;
            _names[index].ForeColor = Blend(TextDark, SurfaceBack, dim);
            _evidences[index].ForeColor = Blend(PathColor, SurfaceBack, dim);
            _notes[index].ForeColor = Blend(NoteColor, SurfaceBack, dim);

            int slide = (int)Math.Round(_rowSlide[index]);
            _pills[index].Location = new Point(Margin, _pillTop[index] + slide);
            _names[index].Location = new Point(_nameLeft[index], _nameTop[index] + slide);
            _evidences[index].Location = new Point(Margin, _evidenceTop[index] + slide);
            _notes[index].Location = new Point(Margin, _noteTop[index] + slide);

            int size = (int)Math.Round(_glyphS[index] * _glyphScale[index]);
            if (size < S(8))
            {
                size = S(8);
            }

            int centerX = _glyphLeft[index] + (_glyphS[index] / 2);
            int centerY = _glyphTop[index] + (_glyphS[index] / 2) + slide;
            _glyphs[index].Size = new Size(size, size);
            _glyphs[index].Location = new Point(centerX - (size / 2), centerY - (size / 2));

            Bitmap? currentGlyph = _glyphs[index].Image as Bitmap;
            if (currentGlyph == null || circleFill != _lastGlyphFill[index] || currentGlyph.Width != size)
            {
                _glyphs[index].Image = MakeGlyphImage(size, circleFill, _glyphChar[index]);
                currentGlyph?.Dispose();
                _lastGlyphFill[index] = circleFill;
            }
        }

        private void LayoutRows()
        {
            int pad = S(16);
            int widestGlyph = Math.Max(_glyphS[0], _glyphS[1]);
            RowTextWidth = SurfaceWidth - (2 * pad) - widestGlyph - S(12);

            // Header: title, subtitle under it, count chip on the far left.
            int titleHeight = TextRenderer.MeasureText(_headerTitle.Text, HeaderFont).Height;
            int subtitleHeight = TextRenderer.MeasureText(_subtitleLabel.Text, SubtitleFont).Height;
            HeaderHeight = pad + titleHeight + S(2) + subtitleHeight + pad;

            int titleWidth = TextRenderer.MeasureText(_headerTitle.Text, HeaderFont).Width;
            _headerTitle.Location = new Point(SurfaceWidth - pad - titleWidth, pad);
            int subtitleWidth = TextRenderer.MeasureText(_subtitleLabel.Text, SubtitleFont).Width;
            _subtitleLabel.Location = new Point(SurfaceWidth - pad - subtitleWidth, pad + titleHeight + S(2));

            Size chipText = TextRenderer.MeasureText(_countLabel.Text, CountFont);
            _countLabel.Size = new Size(chipText.Width + S(36), chipText.Height + S(10));
            _countLabel.Location = new Point(pad, pad + ((titleHeight + S(2) + subtitleHeight) - _countLabel.Height) / 2);
            _countLabel.TextAlign = ContentAlignment.MiddleCenter;
            _countLabel.ImageAlign = ContentAlignment.MiddleCenter;
            Bitmap? oldChip = _countLabel.Image as Bitmap;
            _countLabel.Image = MakeCardImage(_countLabel.Width, _countLabel.Height, _countLabel.Height / 2, ChipBack, ChipBack);
            oldChip?.Dispose();

            _spinner.Location = new Point(pad, pad + S(8));

            int top = HeaderHeight;
            for (int i = 0; i < 2; i++)
            {
                Label name = _names[i];
                Label evidence = _evidences[i];
                Label note = _notes[i];

                int nameHeight = TextRenderer.MeasureText(name.Text, NameFont).Height;
                _nameLeft[i] = pad;
                // Measure from the text, not Control.Visible: before the form is shown every
                // child reports Visible = false, which collapsed the path row to zero height.
                int evidenceHeight = string.IsNullOrEmpty(evidence.Text)
                    ? 0
                    : TextRenderer.MeasureText(evidence.Text, LinkFont, new Size(RowTextWidth, 0), TextFormatFlags.WordBreak).Height;
                int noteHeight = string.IsNullOrEmpty(note.Text)
                    ? 0
                    : TextRenderer.MeasureText(note.Text, EvidenceFont, new Size(RowTextWidth, 0), TextFormatFlags.WordBreak).Height;

                int height = pad + nameHeight + S(4) + evidenceHeight + (noteHeight > 0 ? S(2) + noteHeight : 0) + pad;
                int minimum = Math.Max(MinRowHeight, _pillH[i] + S(16));
                if (height < minimum)
                {
                    height = minimum;
                }

                _rowHeight[i] = height;
                _nameTop[i] = top + pad;
                _evidenceTop[i] = _nameTop[i] + nameHeight + S(4);
                _noteTop[i] = _evidenceTop[i] + evidenceHeight + S(2);
                _pillTop[i] = top + ((height - _pillH[i]) / 2);
                _glyphTop[i] = top + ((height - _glyphS[i]) / 2);

                name.Size = new Size(RowTextWidth, nameHeight);
                name.Location = new Point(pad, _nameTop[i]);
                name.BringToFront();
                evidence.Location = new Point(pad, _evidenceTop[i]);
                evidence.Size = new Size(RowTextWidth, evidenceHeight);
                evidence.BringToFront();
                note.Location = new Point(pad, _noteTop[i]);
                note.Size = new Size(RowTextWidth, noteHeight);
                note.BringToFront();

                top += height + 1;
            }

            _rowLine.Location = new Point(pad, HeaderHeight + _rowHeight[0]);
            _rowLine.Size = new Size(SurfaceWidth - (2 * pad), 1);

            _headerLine.Location = new Point(pad, HeaderHeight);
            _headerLine.Size = new Size(SurfaceWidth - (2 * pad), 1);

            int surfaceHeight = HeaderHeight + _rowHeight[0] + 1 + _rowHeight[1];
            _surface.Size = new Size(SurfaceWidth, surfaceHeight);
            Bitmap? oldCard = _surface.BackgroundImage as Bitmap;
            _surface.BackgroundImage = MakeCardImage(SurfaceWidth, surfaceHeight, S(10), SurfaceBack, BorderLine);
            oldCard?.Dispose();

            int contentBottom = SurfaceTop + surfaceHeight + S(16);
            _log.Location = new Point(Margin, contentBottom);

            int clientHeight = contentBottom + (_log.Visible ? _log.Height + S(12) : 0) + S(40) + S(20);
            int maxClientHeight = (Screen.PrimaryScreen != null ? Screen.PrimaryScreen.WorkingArea.Height : 1080) - S(80);
            ClientSize = new Size(_clientWidth, Math.Min(clientHeight, maxClientHeight));
            LayoutBottomBar();
        }

        private void LayoutBottomBar()
        {
            int bottom = ClientSize.Height - S(20);
            _installButton.Location = new Point(Math.Max(Margin, ClientSize.Width - Margin - _installButton.Width), bottom - _installButton.Height);
            _refreshButton.Location = new Point(Margin, bottom - _refreshButton.Height);
        }

        private static Bitmap MakeCardImage(int width, int height, int radius, Color fill, Color border)
        {
            Bitmap bitmap = new Bitmap(width, height);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = RoundedPath(new Rectangle(0, 0, width - 1, height - 1), radius))
                using (Brush brush = new SolidBrush(fill))
                {
                    graphics.FillPath(brush, path);
                    using (Pen pen = new Pen(border, 1F))
                    {
                        graphics.DrawPath(pen, path);
                    }
                }
            }

            return bitmap;
        }

        private static GraphicsPath RoundedPath(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = Math.Max(1, radius * 2);
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private async Task RefreshChecksAsync()
        {
            if (_checking)
            {
                return;
            }

            _checking = true;
            _refreshButton.Enabled = false;
            _canInstall = false;
            _installButton.BackColor = DisabledBack;
            _installButton.ForeColor = DisabledText;
            StartCheckingVisuals();

            await Task.Delay(300);
            List<CheckResult> results = await Task.Run(() => OfficeCheck.Run());
            _results = results;

            FillRow(0, results[0]);
            FillRow(1, results[1]);
            UpdateState();
            EndCheckingVisuals();

            _checking = false;
            _refreshButton.Enabled = !_installing;
            UpdateState();
        }

        private void FillRow(int index, CheckResult result)
        {
            Color pillBack = result.Installed ? InstalledPillBack : MissingPillBack;
            Color pillText = result.Installed ? InstalledPillText : MissingPillText;
            Color circle = result.Installed ? InstalledCircle : MissingCircle;
            bool hadState = _hasState[index];

            if (hadState)
            {
                _pillBackPrev[index] = Blend(_pillBackPrev[index], _pillBackBase[index], _colorT[index]);
                _pillForePrev[index] = Blend(_pillForePrev[index], _pillForeBase[index], _colorT[index]);
                _glyphBackPrev[index] = Blend(_glyphBackPrev[index], _glyphBackBase[index], _colorT[index]);
                _glyphForePrev[index] = Blend(_glyphForePrev[index], _glyphForeBase[index], _colorT[index]);
            }
            else
            {
                _hasState[index] = true;
                _pillBackPrev[index] = pillBack;
                _pillForePrev[index] = pillText;
                _glyphBackPrev[index] = circle;
                _glyphForePrev[index] = Color.White;
            }

            _pillBackBase[index] = pillBack;
            _pillForeBase[index] = pillText;
            _glyphBackBase[index] = circle;
            _glyphForeBase[index] = Color.White;
            _colorT[index] = hadState ? 0 : 1;

            _pills[index].Text = result.Installed ? "متثبت" : "مش متثبت";
            Size pillSize = TextRenderer.MeasureText(_pills[index].Text, PillFont);
            _pillW[index] = pillSize.Width + S(16);
            _pillH[index] = pillSize.Height + S(8);
            _pills[index].Size = new Size(_pillW[index], _pillH[index]);
            _glyphS[index] = S(22);
            _glyphLeft[index] = SurfaceWidth - S(16) - _glyphS[index];
            _glyphChar[index] = result.Installed ? "check" : "!";
            Bitmap? oldGlyphImage = _glyphs[index].Image as Bitmap;
            _glyphs[index].Image = null;
            oldGlyphImage?.Dispose();
            _lastGlyphFill[index] = Color.Empty;

            string linkPath;
            string note;

            if (DemoLong)
            {
                linkPath = index == 0
                    ? @"C:\Program Files (x86)\Common Files\Microsoft Shared\OFFICE14\mso.dll"
                    : @"C:\Program Files (x86)\Microsoft Office\Office14";
                note = index == 1 ? @"HKLM\SOFTWARE\Microsoft\Office\14.0\Common\InstallRoot" : string.Empty;
            }
            else
            {
                linkPath = result.Path ?? string.Empty;
                note = index == 1
                    ? (result.Installed ? @"HKLM\" + OfficeCheck.OfficeToolsKey : result.Evidence)
                    : string.Empty;
            }

            if (string.IsNullOrEmpty(linkPath) && string.IsNullOrEmpty(note))
            {
                note = result.Evidence;
            }

            _names[index].Text = result.Title;
            _evidences[index].Text = linkPath;
            _evidences[index].Tag = linkPath;
            _evidences[index].Visible = !string.IsNullOrEmpty(linkPath);
            _notes[index].Text = note;
            _notes[index].Visible = !string.IsNullOrEmpty(note);

            LayoutRows();
            ApplyRow(index);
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
            bool anythingMissing = missing > 0;

            _countLabel.Text = "2 مكوّنات، " + (missing == 0 ? "كلها متثبتة" : missing == 1 ? "واحد ناقص" : "الاتنين ناقصين");
            Size countSize = _countLabel.GetPreferredSize(new Size(400, 0));
            _countLabel.Size = countSize;
            _countLabel.Location = new Point(Margin, S(20));

            _canInstall = !_installing && !_checking;
            _installButton.Text = _installing
                ? "جاري التثبيت..."
                : (anythingMissing ? "ثبّت الناقص" : "إعادة التثبيت");
            _installButton.ForeColor = _canInstall ? PrimaryText : DisabledText;
            _installButton.Cursor = _canInstall ? Cursors.Hand : Cursors.Default;

            Size installText = TextRenderer.MeasureText(_installButton.Text, ButtonFont);
            _installButton.Size = new Size(installText.Width + S(40), S(40));
            Bitmap? oldInstall = _installButton.Image as Bitmap;
            _installButton.Image = MakeCardImage(
                _installButton.Width,
                _installButton.Height,
                S(8),
                _canInstall ? Primary : DisabledBack,
                _canInstall ? Primary : DisabledBack);
            oldInstall?.Dispose();

            Size refreshText = TextRenderer.MeasureText(_refreshButton.Text, QuietFont);
            _refreshButton.Size = new Size(refreshText.Width + S(16), S(40));
            _refreshButton.Enabled = !_installing && !_checking;
            LayoutBottomBar();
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
                await RefreshChecksAsync();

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
            LayoutRows();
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
