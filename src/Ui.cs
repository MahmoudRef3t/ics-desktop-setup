using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace IcsDesktopSetup
{
    internal static class Ui
    {
        public static TextBlock Text(string text, double size, Brush ink, FontWeight? weight = null)
        {
            TextBlock block = new TextBlock
            {
                Text = text,
                FontSize = size,
                Foreground = ink,
                FontFamily = Theme.Ui,
                FontWeight = weight ?? FontWeights.Normal,
                TextWrapping = TextWrapping.Wrap
            };
            return block;
        }

        public static TextBlock Mono(string text, double size, Brush ink)
        {
            TextBlock block = new TextBlock
            {
                Text = text,
                FontSize = size,
                Foreground = ink,
                FontFamily = Theme.Mono,
                FlowDirection = FlowDirection.LeftToRight,
                TextAlignment = TextAlignment.Right,
                TextWrapping = TextWrapping.Wrap
            };
            return block;
        }

        public static Border Round(UIElement child, double radius, Brush background, Brush border, Thickness padding)
        {
            return new Border
            {
                CornerRadius = new CornerRadius(radius),
                Background = background,
                BorderBrush = border,
                BorderThickness = new Thickness(1),
                Padding = padding,
                Child = child
            };
        }

        public static Border Separator()
        {
            return new Border { Height = 1, Background = Theme.Line, SnapsToDevicePixels = true };
        }

        public static Button Button(string text, bool primary)
        {
            Button button = new Button
            {
                Content = text,
                FontFamily = Theme.Ui,
                FontSize = 12.5,
                FontWeight = primary ? FontWeights.SemiBold : FontWeights.Normal,
                Padding = new Thickness(18, 8, 18, 9),
                BorderThickness = new Thickness(primary ? 0 : 1),
                Cursor = System.Windows.Input.Cursors.Hand,
                Focusable = false,
                Template = ButtonTemplate()
            };

            if (primary)
            {
                button.Background = Theme.Accent;
                button.Foreground = Brushes.White;
                button.BorderBrush = Brushes.Transparent;
            }
            else
            {
                button.Background = Brushes.White;
                button.Foreground = Theme.IdleInk;
                button.BorderBrush = Freeze("#DCE2EA");
            }

            return button;
        }

        private static ControlTemplate ButtonTemplate()
        {
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);

            ControlTemplate template = new ControlTemplate(typeof(Button)) { VisualTree = border };

            Trigger hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(UIElement.OpacityProperty, 0.88, null));
            template.Triggers.Add(hover);

            Trigger disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45, null));
            disabled.Setters.Add(new Setter(FrameworkElement.CursorProperty, System.Windows.Input.Cursors.Arrow, null));
            template.Triggers.Add(disabled);

            return template;
        }

        private static Brush Freeze(string hex)
        {
            SolidColorBrush brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }
    }

    /// <summary>State chip: a dot and a short label, with the colours of its state.</summary>
    internal sealed class Pill
    {
        private readonly Border _root;
        private readonly Ellipse _dot;
        private readonly TextBlock _label;

        public Pill()
        {
            _dot = new Ellipse { Width = 7, Height = 7, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 7, 0) };
            _label = Ui.Text(string.Empty, 11, Theme.IdleInk);
            _label.FlowDirection = FlowDirection.RightToLeft;
            _label.VerticalAlignment = VerticalAlignment.Center;

            StackPanel stack = new StackPanel { Orientation = Orientation.Horizontal };
            stack.Children.Add(_dot);
            stack.Children.Add(_label);

            _root = new Border
            {
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(11, 5, 11, 5),
                Background = Theme.IdleBg,
                VerticalAlignment = VerticalAlignment.Center,
                Child = stack
            };
        }

        public FrameworkElement Root => _root;

        public void Set(string text, Brush background, Brush ink, Brush dot)
        {
            _label.Text = text;
            _label.Foreground = ink;
            _root.Background = background;
            _dot.Fill = dot;
        }
    }

    /// <summary>The 36x36 square at the start of a row: a tick, a bang, a spinner-ish arrow, a cross.</summary>
    internal sealed class GlyphTile
    {
        private readonly Border _root;
        private readonly TextBlock _glyph;

        public GlyphTile()
        {
            _glyph = Ui.Text(string.Empty, 14, Theme.WarnDot, FontWeights.SemiBold);
            _glyph.HorizontalAlignment = HorizontalAlignment.Center;
            _glyph.VerticalAlignment = VerticalAlignment.Center;
            _glyph.TextAlignment = TextAlignment.Center;

            _root = new Border
            {
                Width = 36,
                Height = 36,
                CornerRadius = new CornerRadius(10),
                Background = Theme.WarnBg,
                VerticalAlignment = VerticalAlignment.Center,
                Child = _glyph
            };
        }

        public FrameworkElement Root => _root;

        public void Set(string glyph, Brush background, Brush ink)
        {
            _glyph.Text = glyph;
            _glyph.Foreground = ink;
            _root.Background = background;
        }
    }
}
