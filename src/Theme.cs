using System.Windows.Media;

namespace IcsDesktopSetup
{
    internal static class Theme
    {
        public static readonly Brush Window = Freeze("#F6F7FB");
        public static readonly Brush Card = Freeze("#FFFFFF");
        public static readonly Brush Line = Freeze("#E9EDF3");
        public static readonly Brush LineSoft = Freeze("#F1F4F8");
        public static readonly Brush Ink = Freeze("#0F172A");
        public static readonly Brush InkSoft = Freeze("#64748B");
        public static readonly Brush InkFaint = Freeze("#94A3B8");
        public static readonly Brush Accent = Freeze("#4F46E5");
        public static readonly Brush AccentSoft = Freeze("#EEF2FF");
        public static readonly Brush AccentInk = Freeze("#4338CA");
        public static readonly Brush Link = Freeze("#2563EB");
        public static readonly Brush OkBg = Freeze("#ECFDF5");
        public static readonly Brush OkInk = Freeze("#047857");
        public static readonly Brush WarnBg = Freeze("#FEF3C7");
        public static readonly Brush WarnInk = Freeze("#B45309");
        public static readonly Brush WarnDot = Freeze("#D97706");
        public static readonly Brush BadBg = Freeze("#FEF2F2");
        public static readonly Brush BadInk = Freeze("#B91C1C");
        public static readonly Brush IdleBg = Freeze("#F1F5F9");
        public static readonly Brush IdleInk = Freeze("#475569");
        public static readonly Brush Footer = Freeze("#FCFCFD");

        public static readonly FontFamily Ui = new FontFamily("Segoe UI");
        public static readonly FontFamily Mono = new FontFamily("Consolas, Courier New");

        private static Brush Freeze(string hex)
        {
            SolidColorBrush brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }
    }
}
