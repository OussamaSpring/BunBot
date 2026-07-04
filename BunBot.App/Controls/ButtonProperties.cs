using System.Windows;
using System.Windows.Media;

namespace BunBot.App.Controls
{
    /// <summary>
    /// Attached properties used by the RippleButton ControlTemplate.
    /// These allow each Style variant to pass per-variant values
    /// (corner radius, state layer brush, etc.) into the shared template
    /// without needing separate templates per variant.
    /// </summary>
    public static class ButtonProperties
    {
        // ──────────────────────────────────────────────
        //  CornerRadius
        //  Used by the button surface Border and state layer Border
        // ──────────────────────────────────────────────
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.RegisterAttached(
                "CornerRadius",
                typeof(CornerRadius),
                typeof(ButtonProperties),
                new PropertyMetadata(new CornerRadius(0)));

        public static CornerRadius GetCornerRadius(DependencyObject obj)
            => (CornerRadius)obj.GetValue(CornerRadiusProperty);

        public static void SetCornerRadius(DependencyObject obj, CornerRadius value)
            => obj.SetValue(CornerRadiusProperty, value);

        // ──────────────────────────────────────────────
        //  StateLayerBrush
        //  The brush applied to PART_StateLayer.
        //  Its alpha encodes the M3 state opacity (hover 4%, focus/pressed 12%).
        //  We keep the brush opaque and drive opacity via animation.
        // ──────────────────────────────────────────────
        public static readonly DependencyProperty StateLayerBrushProperty =
            DependencyProperty.RegisterAttached(
                "StateLayerBrush",
                typeof(Brush),
                typeof(ButtonProperties),
                new PropertyMetadata(null));

        public static Brush GetStateLayerBrush(DependencyObject obj)
            => (Brush)obj.GetValue(StateLayerBrushProperty);

        public static void SetStateLayerBrush(DependencyObject obj, Brush value)
            => obj.SetValue(StateLayerBrushProperty, value);

        // ──────────────────────────────────────────────
        //  RippleBrush
        //  The brush applied to PART_RippleEllipse.
        //  Typically matches the foreground color at low opacity.
        // ──────────────────────────────────────────────
        public static readonly DependencyProperty RippleBrushProperty =
            DependencyProperty.RegisterAttached(
                "RippleBrush",
                typeof(Brush),
                typeof(ButtonProperties),
                new PropertyMetadata(null));

        public static Brush GetRippleBrush(DependencyObject obj)
            => (Brush)obj.GetValue(RippleBrushProperty);

        public static void SetRippleBrush(DependencyObject obj, Brush value)
            => obj.SetValue(RippleBrushProperty, value);

        // ──────────────────────────────────────────────
        //  TextStyle
        //  The Style applied to PART_Label TextBlock.
        //  Allows switching between LabelLarge and TitleMedium per variant.
        // ──────────────────────────────────────────────
        public static readonly DependencyProperty TextStyleProperty =
            DependencyProperty.RegisterAttached(
                "TextStyle",
                typeof(Style),
                typeof(ButtonProperties),
                new PropertyMetadata(null));

        public static Style GetTextStyle(DependencyObject obj)
            => (Style)obj.GetValue(TextStyleProperty);

        public static void SetTextStyle(DependencyObject obj, Style value)
            => obj.SetValue(TextStyleProperty, value);

    }
}