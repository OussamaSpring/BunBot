using MaterialDesignThemes.Wpf;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace BunBot.App.Controls
{

    /// <summary>
    /// Button variant types for Material Design 3 styling
    /// </summary>
    public enum ButtonVariant { Filled, Outlined, Tonal, Text }

    /// <summary>
    /// Button shape types
    /// </summary>
    public enum ButtonShape
    {
        Square,
        Round
    }

    /// <summary>
    /// A custom button control that supports Material Design 3 ripple effect,
    /// state layers, SVG icon via Path geometry, and variant/shape switching.
    /// </summary>
    [TemplatePart(Name = "PART_RippleEllipse", Type = typeof(Ellipse))]
    [TemplatePart(Name = "PART_StateLayer", Type = typeof(Border))]
    [TemplatePart(Name = "PART_RippleContainer", Type = typeof(Border))]  // ← Change from Grid to Border
    public class RippleButton : Button
    {
        // ──────────────────────────────────────────────
        //  Static constructor — override default style key
        // ──────────────────────────────────────────────
        static RippleButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(RippleButton),
                new FrameworkPropertyMetadata(typeof(RippleButton)));
        }

        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(nameof(Text), typeof(string),
                typeof(RippleButton), new PropertyMetadata(string.Empty));

        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        public static readonly DependencyProperty IconDataProperty =
            DependencyProperty.Register(nameof(IconData), typeof(Geometry),
                typeof(RippleButton), new PropertyMetadata(null));

        public Geometry IconData
        {
            get => (Geometry)GetValue(IconDataProperty);
            set => SetValue(IconDataProperty, value);
        }

        public static readonly DependencyProperty IconVisibilityProperty =
            DependencyProperty.Register(nameof(IconVisibility), typeof(Visibility),
                typeof(RippleButton), new PropertyMetadata(Visibility.Collapsed));

        public Visibility IconVisibility
        {
            get => (Visibility)GetValue(IconVisibilityProperty);
            set => SetValue(IconVisibilityProperty, value);
        }

        public static readonly DependencyProperty PackIconKindProperty =
            DependencyProperty.Register(nameof(PackIconKind), typeof(PackIconKind),
                typeof(RippleButton), new PropertyMetadata(PackIconKind.HelpCircle));

        public PackIconKind PackIconKind
        {
            get => (PackIconKind)GetValue(PackIconKindProperty);
            set => SetValue(PackIconKindProperty, value);
        }

        public static readonly DependencyProperty IsToggledProperty =
            DependencyProperty.Register(
                nameof(IsToggled),
                typeof(bool),
                typeof(RippleButton),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public bool IsToggled
        {
            get => (bool)GetValue(IsToggledProperty);
            set => SetValue(IsToggledProperty, value);
        }

        public static readonly DependencyProperty IsToggleButtonProperty =
            DependencyProperty.Register(
                nameof(IsToggleButton),
                typeof(bool),
                typeof(RippleButton),
                new PropertyMetadata(false));

        public bool IsToggleButton
        {
            get => (bool)GetValue(IsToggleButtonProperty);
            set => SetValue(IsToggleButtonProperty, value);
        }


        // ──────────────────────────────────────────────
        //  Template parts
        // ──────────────────────────────────────────────
        private Ellipse? _rippleEllipse;
        private Border? _stateLayer;
        private Border? _rippleContainer;
        private Point? _lastPointerDown;
        private Storyboard? _activeRippleStoryboard;

        // ──────────────────────────────────────────────
        //  OnApplyTemplate
        // ──────────────────────────────────────────────
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _rippleEllipse = GetTemplateChild("PART_RippleEllipse") as Ellipse;
            _stateLayer = GetTemplateChild("PART_StateLayer") as Border;
            _rippleContainer = GetTemplateChild("PART_RippleContainer") as Border;

            // Apply rounded rectangle clipping to the ripple container
            if (_rippleContainer != null)
            {
                SizeChanged += (s, e) => ApplyRippleClip();
                ApplyRippleClip();
            }
        }

        private void ApplyRippleClip()
        {
            if (_rippleContainer == null) return;

            // Get corner radius from attached property
            var cornerRadius = ButtonProperties.GetCornerRadius(this);
            double radius = cornerRadius.TopLeft;  // Use TopLeft (all corners should be same)

            // Create a rounded rectangle clip geometry
            var clipGeometry = new RectangleGeometry(
                new Rect(0, 0, _rippleContainer.ActualWidth, _rippleContainer.ActualHeight),
                radius, radius);

            _rippleContainer.Clip = clipGeometry;
        }

        // ──────────────────────────────────────────────
        //  IconData/PackIconKind changed — auto-toggle IconVisibility
        // ──────────────────────────────────────────────
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (e.Property == IconDataProperty || e.Property == PackIconKindProperty)
            {
                // Show icon if either IconData (SVG) or PackIconKind is set
                bool hasIconData = IconData is Geometry;
                bool hasPackIcon = PackIconKind != PackIconKind.HelpCircle;

                IconVisibility = (hasIconData || hasPackIcon)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        protected override void OnPreviewMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
        {
            _lastPointerDown = e.GetPosition(this);
            base.OnPreviewMouseLeftButtonDown(e);
        }

        // ──────────────────────────────────────────────
        //  Ripple on click
        // ──────────────────────────────────────────────
        protected override void OnClick()
        {
            if (IsToggleButton)
                IsToggled = !IsToggled;

            PlayRipple();
            base.OnClick();
        }

        private void PlayRipple()
        {
            if (_rippleEllipse == null || _rippleContainer == null) return;

            _activeRippleStoryboard?.Stop();

            // Origin at pointer position when clicked, or center for keyboard activation
            var origin = _lastPointerDown ?? new Point(ActualWidth / 2, ActualHeight / 2);
            _lastPointerDown = null;

            // Size the ripple to reach the farthest corner from origin
            double dx = Math.Max(origin.X, ActualWidth - origin.X);
            double dy = Math.Max(origin.Y, ActualHeight - origin.Y);
            double radius = Math.Sqrt((dx * dx) + (dy * dy)) * 1.15;
            double size = Math.Max(1, radius * 2);

            _rippleEllipse.Width = size;
            _rippleEllipse.Height = size;
            _rippleEllipse.Margin = new Thickness(
                origin.X - radius,
                origin.Y - radius,
                0, 0);

            var sb = new Storyboard();
            Timeline.SetDesiredFrameRate(sb, 120);

            var expandEase = new QuarticEase { EasingMode = EasingMode.EaseOut };

            // Scale: 0.08 → 1 over 460ms
            var scaleX = new DoubleAnimation
            {
                From = 0.08,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(460),
                EasingFunction = expandEase
            };
            var scaleY = scaleX.Clone();

            Storyboard.SetTarget(scaleX, _rippleEllipse);
            Storyboard.SetTarget(scaleY, _rippleEllipse);
            Storyboard.SetTargetProperty(scaleX,
                new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleX)"));
            Storyboard.SetTargetProperty(scaleY,
                new PropertyPath("(UIElement.RenderTransform).(ScaleTransform.ScaleY)"));

            // M3-style soft opacity envelope (no harsh 1.0 flash)
            var fade = new DoubleAnimationUsingKeyFrames();
            fade.KeyFrames.Add(new SplineDoubleKeyFrame(0.18,
                KeyTime.FromTimeSpan(TimeSpan.Zero)));
            fade.KeyFrames.Add(new SplineDoubleKeyFrame(0.14,
                KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(160)),
                new KeySpline(0.2, 0, 0, 1)));
            fade.KeyFrames.Add(new SplineDoubleKeyFrame(0,
                KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(480)),
                new KeySpline(0.2, 0, 0, 1)));

            Storyboard.SetTarget(fade, _rippleEllipse);
            Storyboard.SetTargetProperty(fade, new PropertyPath(UIElement.OpacityProperty));

            sb.Children.Add(scaleX);
            sb.Children.Add(scaleY);
            sb.Children.Add(fade);

            // Reset before playing
            _rippleEllipse.Opacity = 0;
            _rippleEllipse.RenderTransform = new ScaleTransform(0.08, 0.08)
            {
                CenterX = size / 2,
                CenterY = size / 2
            };

            _activeRippleStoryboard = sb;
            sb.Begin();
        }
    }
}