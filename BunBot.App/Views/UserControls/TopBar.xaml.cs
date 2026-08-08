using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BunBot.App.Views.UserControls
{
    public enum TopBarMode
    {
        NewChat,
        TemporaryActive,
        ExistingChat
    }

    public partial class TopBar : UserControl
    {
        // ──────────────────────────────────────────────
        //  Dependency Properties
        // ──────────────────────────────────────────────

        public static readonly DependencyProperty ModeProperty =
            DependencyProperty.Register(
                nameof(Mode),
                typeof(TopBarMode),
                typeof(TopBar),
                new PropertyMetadata(TopBarMode.NewChat, OnModeChanged));

        public TopBarMode Mode
        {
            get => (TopBarMode)GetValue(ModeProperty);
            set => SetValue(ModeProperty, value);
        }

        public static readonly DependencyProperty IconCommandProperty =
            DependencyProperty.Register(
                nameof(IconCommand),
                typeof(ICommand),
                typeof(TopBar),
                new PropertyMetadata(null));

        public ICommand? IconCommand
        {
            get => (ICommand?)GetValue(IconCommandProperty);
            set => SetValue(IconCommandProperty, value);
        }

        public static readonly DependencyProperty ModelsProperty =
            DependencyProperty.Register(
                nameof(Models),
                typeof(ObservableCollection<ModelItem>),
                typeof(TopBar),
                new PropertyMetadata(null));

        public ObservableCollection<ModelItem> Models
        {
            get => (ObservableCollection<ModelItem>)GetValue(ModelsProperty);
            set => SetValue(ModelsProperty, value);
        }

        public static readonly DependencyProperty SelectedModelProperty =
            DependencyProperty.Register(
                nameof(SelectedModel),
                typeof(ModelItem),
                typeof(TopBar),
                new FrameworkPropertyMetadata(null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public ModelItem? SelectedModel
        {
            get => (ModelItem?)GetValue(SelectedModelProperty);
            set => SetValue(SelectedModelProperty, value);
        }

        public static readonly DependencyProperty IsModelLockedProperty =
            DependencyProperty.Register(
                nameof(IsModelLocked),
                typeof(bool),
                typeof(TopBar),
                new PropertyMetadata(false));

        public bool IsModelLocked
        {
            get => (bool)GetValue(IsModelLockedProperty);
            set => SetValue(IsModelLockedProperty, value);
        }

        // ──────────────────────────────────────────────
        //  Constructor
        // ──────────────────────────────────────────────
        public TopBar()
        {
            InitializeComponent();
        }

        // ──────────────────────────────────────────────
        //  Mode changed — show the right button
        // ──────────────────────────────────────────────
        private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var bar = (TopBar)d;
            var mode = (TopBarMode)e.NewValue;

            bar.TemporaryButton.Visibility = mode == TopBarMode.NewChat ? Visibility.Visible : Visibility.Collapsed;
            bar.ExitTemporaryButton.Visibility = mode == TopBarMode.TemporaryActive ? Visibility.Visible : Visibility.Collapsed;
            bar.DeleteButton.Visibility = mode == TopBarMode.ExistingChat ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
