using BunBot.Models;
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
        public event Action? HamburgerClicked;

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

        public static readonly DependencyProperty ShowHamburgerProperty =
            DependencyProperty.Register(
                nameof(ShowHamburger),
                typeof(bool),
                typeof(TopBar),
                new PropertyMetadata(false));

        public bool ShowHamburger
        {
            get => (bool)GetValue(ShowHamburgerProperty);
            set => SetValue(ShowHamburgerProperty, value);
        }

        public static readonly DependencyProperty ToggleTemporaryCommandProperty =
            DependencyProperty.Register(
                nameof(ToggleTemporaryCommand),
                typeof(ICommand),
                typeof(TopBar),
                new PropertyMetadata(null));

        public ICommand? ToggleTemporaryCommand
        {
            get => (ICommand?)GetValue(ToggleTemporaryCommandProperty);
            set => SetValue(ToggleTemporaryCommandProperty, value);
        }

        public static readonly DependencyProperty DeleteChatCommandProperty =
            DependencyProperty.Register(
                nameof(DeleteChatCommand),
                typeof(ICommand),
                typeof(TopBar),
                new PropertyMetadata(null));

        public ICommand? DeleteChatCommand
        {
            get => (ICommand?)GetValue(DeleteChatCommandProperty);
            set => SetValue(DeleteChatCommandProperty, value);
        }

        public static readonly DependencyProperty ModelsProperty =
            DependencyProperty.Register(
                nameof(Models),
                typeof(ObservableCollection<ModelMetadata>),
                typeof(TopBar),
                new PropertyMetadata(null));

        public ObservableCollection<ModelMetadata> Models
        {
            get => (ObservableCollection<ModelMetadata>)GetValue(ModelsProperty);
            set => SetValue(ModelsProperty, value);
        }

        public static readonly DependencyProperty SelectedModelProperty =
            DependencyProperty.Register(
                nameof(SelectedModel),
                typeof(ModelMetadata),
                typeof(TopBar),
                new FrameworkPropertyMetadata(null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public ModelMetadata? SelectedModel
        {
            get => (ModelMetadata?)GetValue(SelectedModelProperty);
            set => SetValue(SelectedModelProperty, value);
        }

        public static readonly DependencyProperty SelectModelCommandProperty =
            DependencyProperty.Register(
                nameof(SelectModelCommand),
                typeof(ICommand),
                typeof(TopBar),
                new PropertyMetadata(null));

        public ICommand? SelectModelCommand
        {
            get => (ICommand?)GetValue(SelectModelCommandProperty);
            set => SetValue(SelectModelCommandProperty, value);
        }

        public static readonly DependencyProperty AddModelCommandProperty =
            DependencyProperty.Register(
                nameof(AddModelCommand),
                typeof(ICommand),
                typeof(TopBar),
                new PropertyMetadata(null));

        public ICommand? AddModelCommand
        {
            get => (ICommand?)GetValue(AddModelCommandProperty);
            set => SetValue(AddModelCommandProperty, value);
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

        public TopBar()
        {
            InitializeComponent();
        }

        private void HamburgerButton_Click(object sender, RoutedEventArgs e)
            => HamburgerClicked?.Invoke();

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
