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
        private static readonly Color DisabledText = Color.FromArgb(100, 116, 139);

        // One place for the three states. Installed: #DCFCE7 / #15803D / circle #16A34A.
        // Missing: #FEF3C7 / #B45309 / circle #D97706. Unknown: #E2E8F0 / #475569 / circle #94A3B8.
        private static readonly Color InstalledPillBack = ColorTranslator.FromHtml("#DCFCE7");
        private static readonly Color InstalledPillText = ColorTranslator.FromHtml("#15803D");
        private static readonly Color InstalledCircle = ColorTranslator.FromHtml("#16A34A");
        private static readonly Color MissingPillBack = ColorTranslator.FromHtml("#FEF3C7");
        private static readonly Color MissingPillText = ColorTranslator.FromHtml("#B45309");
        private static readonly Color MissingCircle = ColorTranslator.FromHtml("#D97706");
        private static readonly Color UnknownPillBack = ColorTranslator.FromHtml("#E2E8F0");
        private static readonly Color UnknownPillText = ColorTranslator.FromHtml("#475569");
        private static readonly Color UnknownCircle = ColorTranslator.FromHtml("#94A3B8");
        private static readonly Color CircleGlyphText = Color.White;

        private static readonly Font HeaderFont = new Font("Segoe UI", 12.5F, FontStyle.Bold);
        private static readonly Font CountFont = new Font("Segoe UI", 9F);
        private static readonly Font NameFont = new Font("Segoe UI", 11F, FontStyle.Bold);
        private static readonly Font EvidenceFont = new Font("Segoe UI", 8.5F);
        private static readonly Font PillFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        private static readonly Font GlyphFont = new Font("Segoe UI", 10F, FontStyle.Bold);
        private static readonly Font ButtonFont = new Font("Segoe UI", 10F, FontStyle.Bold);
        private static readonly Font QuietFont = new Font("Segoe UI", 9.5F);

        private const int Margin = 24;
        private const int SurfaceLeft = 24;
        private const int SurfaceTop = 20;
        private const int SurfaceWidth = 852;
        private const int HeaderHeight = 56;
        private const int RowHeight = 76;
        private const int SurfaceHeight = HeaderHeight + RowHeight + 1 + RowHeight;
        private const int GlyphSize = 28;
        private const int RowTextWidth = SurfaceWidth - Margin - 68;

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
        private readonly ProgressBar _spinner = new ProgressBar();
        private readonly Label[] _names = new Label[2];
        private readonly Label[] _evidences = new Label[2];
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
        private readonly int[] _nameLeft = new int[2];
        private readonly int[] _evidenceLeft = new int[2];
        private readonly int[] _pillTop = new int[2];
        private readonly int[] _nameTop = new int[2];
        private readonly int[] _evidenceTop = new int[2];
        private readonly int[] _glyphTop = new int[2];
        private readonly int[] _glyphLeft = new int[2];
        private readonly string[] _glyphChar = { string.Empty, string.Empty };
        private readonly Color[] _lastPillFill = { Color.Empty, Color.Empty };
        private readonly Color[] _lastGlyphFill = { Color.Empty, Color.Empty };

        private readonly List<Anim> _anims = new List<Anim>();
        private readonly System.Windows.Forms.Timer _animTimer = new System.Windows.Forms.Timer { Interval = 15 };

        private readonly ToolTip _tip = new ToolTip();
        private readonly TextBox _log = new TextBox();
        private readonly Button _installButton = new Button();
        private readonly Button _refreshButton = new Button();

        private List<CheckResult> _results = new List<CheckResult>();
        private CancellationTokenSource? _cts;
        private string? _officeFolder;
        public static bool DemoLong { get; set; }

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

        private void BuildUi()
        {
            SuspendLayout();

            Text = "ICS Desktop Setup - متطلبات Office";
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

            Label header = MakeText("مكوّنات Office", HeaderFont, TextDark, SurfaceWidth - Margin, 15, 400);
            _surface.Controls.Add(header);

            _countLabel.AutoSize = true;
            _countLabel.RightToLeft = RightToLeft.Yes;
            _countLabel.TextAlign = ContentAlignment.MiddleLeft;
            _countLabel.Font = CountFont;
            _countLabel.ForeColor = TextMuted;
            _countLabel.Text = string.Empty;
            _countLabel.Location = new Point(Margin, 20);
            _surface.Controls.Add(_countLabel);

            _spinner.Style = ProgressBarStyle.Marquee;
            _spinner.MarqueeAnimationSpeed = 30;
            _spinner.Location = new Point(Margin, 26);
            _spinner.Size = new Size(130, 8);
            _spinner.Visible = false;
            _surface.Controls.Add(_spinner);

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

            _log.Location = new Point(Margin, 252);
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
            _installButton.AutoSize = true;
            _installButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _installButton.Padding = new Padding(22, 8, 22, 8);
            _installButton.MinimumSize = new Size(150, 44);
            _installButton.FlatStyle = FlatStyle.Flat;
            _installButton.FlatAppearance.BorderSize = 0;
            _installButton.BackColor = Primary;
            _installButton.ForeColor = PrimaryText;
            _installButton.Font = ButtonFont;
            _installButton.Cursor = Cursors.Hand;
            _installButton.Click += Install_Click;
            Controls.Add(_installButton);

            _refreshButton.Text = "إعادة الفحص";
            _refreshButton.AutoSize = true;
            _refreshButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _refreshButton.Padding = new Padding(16, 8, 16, 8);
            _refreshButton.MinimumSize = new Size(120, 44);
            _refreshButton.FlatStyle = FlatStyle.Flat;
            _refreshButton.FlatAppearance.BorderSize = 0;
            _refreshButton.BackColor = PageBack;
            _refreshButton.ForeColor = Color.FromArgb(71, 85, 105);
            _refreshButton.Font = QuietFont;
            _refreshButton.Cursor = Cursors.Hand;
            _refreshButton.Click += (sender, e) => RefreshChecksAsync();
            Controls.Add(_refreshButton);

            LayoutBottomBar();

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

        private void LayoutBottomBar()
        {
            int bottom = ClientSize.Height - Margin;
            _installButton.Location = new Point(ClientSize.Width - Margin - _installButton.Width, bottom - _installButton.Height);
            _refreshButton.Location = new Point(Margin, bottom - _refreshButton.Height);
        }

        private void BuildRow(int index, int top)
        {
            Label pill = new Label
            {
                AutoSize = false,
                Size = new Size(88, 30),
                Location = new Point(Margin, top + 23),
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
                Location = new Point(SurfaceWidth - Margin - GlyphSize, top + 24),
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleCenter,
                Font = GlyphFont,
                BackColor = SurfaceBack,
                Text = string.Empty
            };
            _surface.Controls.Add(glyph);
            _glyphs[index] = glyph;

            Label name = MakeText(string.Empty, NameFont, TextDark, SurfaceWidth - 68, top + 15, RowTextWidth);
            _surface.Controls.Add(name);
            _names[index] = name;

            Label evidence = MakeText(string.Empty, EvidenceFont, TextMuted, SurfaceWidth - 68, top + 41, RowTextWidth);
            _surface.Controls.Add(evidence);
            _evidences[index] = evidence;

            _pillTop[index] = top + 23;
            _nameTop[index] = top + 15;
            _evidenceTop[index] = top + 41;
            _glyphTop[index] = top + 24;
            _glyphLeft[index] = SurfaceWidth - Margin - GlyphSize;
            _nameLeft[index] = SurfaceWidth - 68;
            _evidenceLeft[index] = SurfaceWidth - 68;

            // Neutral grey until a real result lands, so no paint ever falls back to black.
            _pillBackBase[index] = UnknownPillBack;
            _pillForeBase[index] = UnknownPillText;
            _glyphBackBase[index] = UnknownCircle;
            _glyphForeBase[index] = CircleGlyphText;
            _pillBackPrev[index] = UnknownPillBack;
            _pillForePrev[index] = UnknownPillText;
            _glyphBackPrev[index] = UnknownCircle;
            _glyphForePrev[index] = CircleGlyphText;
            _colorT[index] = 1;
            _pills[index].BackColor = SurfaceBack;
            _pills[index].ForeColor = UnknownPillText;
            _glyphs[index].BackColor = SurfaceBack;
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
                    // Drawn as lines, not a font character, so no font can turn it into a box.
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

        private void RunAnim(double durationMs, double delayMs, Action<double> apply, Action? done = null)
        {
            _anims.Add(new Anim
            {
                Duration = durationMs,
                Delay = delayMs,
                Apply = apply,
                Done = done
            });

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

            if (pillFill != _lastPillFill[index] || _pills[index].Image == null)
            {
                Bitmap? oldPill = _pills[index].Image as Bitmap;
                _pills[index].Image = MakePillImage(_pills[index].Width, _pills[index].Height, pillFill);
                oldPill?.Dispose();
                _lastPillFill[index] = pillFill;
            }

            _pills[index].ForeColor = pillText;
            _names[index].ForeColor = Blend(TextDark, SurfaceBack, dim);
            _evidences[index].ForeColor = Blend(TextMuted, SurfaceBack, dim);

            int slide = (int)Math.Round(_rowSlide[index]);
            _pills[index].Location = new Point(Margin, _pillTop[index] + slide);
            _names[index].Location = new Point(_nameLeft[index], _nameTop[index] + slide);
            _evidences[index].Location = new Point(_evidenceLeft[index], _evidenceTop[index] + slide);

            int size = (int)Math.Round(GlyphSize * _glyphScale[index]);
            if (size < 8)
            {
                size = 8;
            }

            int centerX = _glyphLeft[index] + (GlyphSize / 2);
            int centerY = _glyphTop[index] + (GlyphSize / 2) + slide;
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

        private static string LongEvidence(int index)
        {
            return index == 0
                ? @"C:\Program Files (x86)\Common Files\Microsoft Shared\OFFICE14\mso.dll"
                : @"HKLM\SOFTWARE\Microsoft\Office\14.0\Common\InstallRoot = C:\Program Files (x86)\Microsoft Office\Office14";
        }

        private static string ElideMiddle(string text, Font font, int maxWidth)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            if (TextRenderer.MeasureText(text, font).Width <= maxWidth)
            {
                return text;
            }

            const string Tail = "...";
            int low = 0;
            int high = text.Length;

            while (low < high)
            {
                int keep = (low + high + 1) / 2;
                string candidate = Shorten(text, keep, Tail);
                if (TextRenderer.MeasureText(candidate, font).Width <= maxWidth)
                {
                    low = keep;
                }
                else
                {
                    high = keep - 1;
                }
            }

            return Shorten(text, low, Tail);
        }

        private static string Shorten(string text, int keep, string tail)
        {
            if (keep <= 0)
            {
                return tail;
            }

            if (keep >= text.Length)
            {
                return text;
            }

            int head = (keep + 1) / 2;
            int back = keep - head;
            return text.Substring(0, head) + tail + text.Substring(text.Length - back);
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

            if (_hasState[index])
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
                _glyphForePrev[index] = CircleGlyphText;
            }

            _pillBackBase[index] = pillBack;
            _pillForeBase[index] = pillText;
            _glyphBackBase[index] = circle;
            _glyphForeBase[index] = CircleGlyphText;
            _colorT[index] = hadState ? 0 : 1;

            _pills[index].Text = result.Installed ? "متثبت" : "مش متثبت";
            _glyphChar[index] = result.Installed ? "check" : "!";
            Bitmap? oldGlyphImage = _glyphs[index].Image as Bitmap;
            _glyphs[index].Image = null;
            oldGlyphImage?.Dispose();
            _lastGlyphFill[index] = Color.Empty;

            Label name = _names[index];
            name.Text = ElideMiddle(result.Title, NameFont, RowTextWidth);
            Size nameSize = name.GetPreferredSize(new Size(RowTextWidth, 0));
            name.Size = nameSize;
            _nameLeft[index] = Math.Max(Margin, (SurfaceWidth - 68) - nameSize.Width);
            _tip.SetToolTip(name, result.Title);

            Label evidence = _evidences[index];
            string evidenceText = DemoLong ? LongEvidence(index) : result.Evidence;
            evidence.Text = ElideMiddle(evidenceText, EvidenceFont, RowTextWidth);
            Size evidenceSize = evidence.GetPreferredSize(new Size(RowTextWidth, 0));
            evidence.Size = evidenceSize;
            _evidenceLeft[index] = Math.Max(Margin, (SurfaceWidth - 68) - evidenceSize.Width);
            _tip.SetToolTip(evidence, evidenceText);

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

            _countLabel.Text = "2 مكوّنات، " + (missing == 0 ? "كلها متثبتة" : missing == 1 ? "واحد ناقص" : "الاتنين ناقصين");
            Size countSize = _countLabel.GetPreferredSize(new Size(400, 0));
            _countLabel.Size = countSize;
            _countLabel.Location = new Point(Margin, 20);

            _canInstall = sharedMissing && !_installing && !_checking;
            _installButton.Text = _installing
                ? "جاري التثبيت..."
                : (sharedMissing ? "ثبّت الناقص" : "كل حاجة متثبتة");

            // Kept enabled so the colours stay under our control; clicks are ignored when _canInstall is false.
            _installButton.BackColor = _canInstall ? Primary : DisabledBack;
            _installButton.ForeColor = _canInstall ? PrimaryText : DisabledText;
            _installButton.FlatAppearance.MouseOverBackColor = _canInstall ? Primary : DisabledBack;
            _installButton.FlatAppearance.MouseDownBackColor = _canInstall ? Primary : DisabledBack;
            _installButton.Cursor = _canInstall ? Cursors.Hand : Cursors.Default;
            _installButton.TabStop = _canInstall;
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
            if (!_canInstall || _installing)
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
            ClientSize = new Size(900, visible ? 384 : 320);
            LayoutBottomBar();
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
