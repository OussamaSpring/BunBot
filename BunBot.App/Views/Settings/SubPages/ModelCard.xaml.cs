using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BunBot.App.Views.Settings.SubPages
{
    public enum ModelCardAction { Delete, Download }

    public partial class ModelCard : UserControl
    {
        // ── Action ──
        public static readonly DependencyProperty ActionProperty =
            DependencyProperty.Register(nameof(Action), typeof(ModelCardAction),
                typeof(ModelCard), new PropertyMetadata(ModelCardAction.Delete, OnActionChanged));

        public ModelCardAction Action
        {
            get => (ModelCardAction)GetValue(ActionProperty);
            set => SetValue(ActionProperty, value);
        }

        private static void OnActionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((ModelCard)d).UpdateActionButtons();
        }

        private void UpdateActionButtons()
        {
            bool isDownloadCard = Action == ModelCardAction.Download;
            DeleteBtn.Visibility = Action == ModelCardAction.Delete ? Visibility.Visible : Visibility.Collapsed;
            DownloadBtn.Visibility = isDownloadCard && !IsDownloading && !IsPaused && !IsAlreadyDownloaded ? Visibility.Visible : Visibility.Collapsed;
            PauseDownloadBtn.Visibility = isDownloadCard && IsDownloading ? Visibility.Visible : Visibility.Collapsed;
            ResumeDownloadBtn.Visibility = isDownloadCard && !IsDownloading && IsPaused ? Visibility.Visible : Visibility.Collapsed;
            CancelDownloadBtn.Visibility = isDownloadCard && (IsDownloading || IsPaused) ? Visibility.Visible : Visibility.Collapsed;
            DownloadedBadge.Visibility = isDownloadCard && !IsDownloading && !IsPaused && IsAlreadyDownloaded ? Visibility.Visible : Visibility.Collapsed;
            DownloadProgressPanel.Visibility = isDownloadCard && (IsDownloading || IsPaused) ? Visibility.Visible : Visibility.Collapsed;
        }

        // ── Commands ──
        public static readonly DependencyProperty DeleteCommandProperty =
            DependencyProperty.Register(nameof(DeleteCommand), typeof(ICommand),
                typeof(ModelCard), new PropertyMetadata(null));

        public ICommand? DeleteCommand
        {
            get => (ICommand?)GetValue(DeleteCommandProperty);
            set => SetValue(DeleteCommandProperty, value);
        }

        public static readonly DependencyProperty DownloadCommandProperty =
            DependencyProperty.Register(nameof(DownloadCommand), typeof(ICommand),
                typeof(ModelCard), new PropertyMetadata(null));

        public ICommand? DownloadCommand
        {
            get => (ICommand?)GetValue(DownloadCommandProperty);
            set => SetValue(DownloadCommandProperty, value);
        }

        public static readonly DependencyProperty CancelDownloadCommandProperty =
            DependencyProperty.Register(nameof(CancelDownloadCommand), typeof(ICommand),
                typeof(ModelCard), new PropertyMetadata(null));

        public ICommand? CancelDownloadCommand
        {
            get => (ICommand?)GetValue(CancelDownloadCommandProperty);
            set => SetValue(CancelDownloadCommandProperty, value);
        }

        public static readonly DependencyProperty PauseDownloadCommandProperty =
            DependencyProperty.Register(nameof(PauseDownloadCommand), typeof(ICommand),
                typeof(ModelCard), new PropertyMetadata(null));

        public ICommand? PauseDownloadCommand
        {
            get => (ICommand?)GetValue(PauseDownloadCommandProperty);
            set => SetValue(PauseDownloadCommandProperty, value);
        }

        public static readonly DependencyProperty ResumeDownloadCommandProperty =
            DependencyProperty.Register(nameof(ResumeDownloadCommand), typeof(ICommand),
                typeof(ModelCard), new PropertyMetadata(null));

        public ICommand? ResumeDownloadCommand
        {
            get => (ICommand?)GetValue(ResumeDownloadCommandProperty);
            set => SetValue(ResumeDownloadCommandProperty, value);
        }

        public static readonly DependencyProperty ShowDescriptionProperty =
            DependencyProperty.Register(nameof(ShowDescription), typeof(bool),
                typeof(ModelCard), new PropertyMetadata(true));

        public bool ShowDescription
        {
            get => (bool)GetValue(ShowDescriptionProperty);
            set => SetValue(ShowDescriptionProperty, value);
        }

        public static readonly DependencyProperty IsDownloadingProperty =
            DependencyProperty.Register(nameof(IsDownloading), typeof(bool),
                typeof(ModelCard), new PropertyMetadata(false, OnActionChanged));

        public bool IsDownloading
        {
            get => (bool)GetValue(IsDownloadingProperty);
            set => SetValue(IsDownloadingProperty, value);
        }

        public static readonly DependencyProperty IsPausedProperty =
            DependencyProperty.Register(nameof(IsPaused), typeof(bool),
                typeof(ModelCard), new PropertyMetadata(false, OnActionChanged));

        public bool IsPaused
        {
            get => (bool)GetValue(IsPausedProperty);
            set => SetValue(IsPausedProperty, value);
        }

        public static readonly DependencyProperty IsAlreadyDownloadedProperty =
            DependencyProperty.Register(nameof(IsAlreadyDownloaded), typeof(bool),
                typeof(ModelCard), new PropertyMetadata(false, OnActionChanged));

        public bool IsAlreadyDownloaded
        {
            get => (bool)GetValue(IsAlreadyDownloadedProperty);
            set => SetValue(IsAlreadyDownloadedProperty, value);
        }

        public static readonly DependencyProperty DownloadProgressProperty =
            DependencyProperty.Register(nameof(DownloadProgress), typeof(double),
                typeof(ModelCard), new PropertyMetadata(0.0));

        public double DownloadProgress
        {
            get => (double)GetValue(DownloadProgressProperty);
            set => SetValue(DownloadProgressProperty, value);
        }

        public static readonly DependencyProperty DownloadStatusTextProperty =
            DependencyProperty.Register(nameof(DownloadStatusText), typeof(string),
                typeof(ModelCard), new PropertyMetadata(string.Empty));

        public string DownloadStatusText
        {
            get => (string)GetValue(DownloadStatusTextProperty);
            set => SetValue(DownloadStatusTextProperty, value);
        }

        // ── Data properties ──
        public static readonly DependencyProperty ModelNameProperty =
            DependencyProperty.Register(nameof(ModelName), typeof(string),
                typeof(ModelCard), new PropertyMetadata(string.Empty));

        public string ModelName
        {
            get => (string)GetValue(ModelNameProperty);
            set => SetValue(ModelNameProperty, value);
        }

        public static readonly DependencyProperty ModelSizeProperty =
            DependencyProperty.Register(nameof(ModelSize), typeof(string),
                typeof(ModelCard), new PropertyMetadata(string.Empty));

        public string ModelSize
        {
            get => (string)GetValue(ModelSizeProperty);
            set => SetValue(ModelSizeProperty, value);
        }

        public static readonly DependencyProperty DescriptionProperty =
            DependencyProperty.Register(nameof(Description), typeof(string),
                typeof(ModelCard), new PropertyMetadata(string.Empty));

        public string Description
        {
            get => (string)GetValue(DescriptionProperty);
            set => SetValue(DescriptionProperty, value);
        }

        public static readonly DependencyProperty RatingProperty =
            DependencyProperty.Register(nameof(Rating), typeof(string),
                typeof(ModelCard), new PropertyMetadata(string.Empty));

        public string Rating
        {
            get => (string)GetValue(RatingProperty);
            set => SetValue(RatingProperty, value);
        }

        public static readonly DependencyProperty FileSizeProperty =
            DependencyProperty.Register(nameof(FileSize), typeof(string),
                typeof(ModelCard), new PropertyMetadata(string.Empty));

        public string FileSize
        {
            get => (string)GetValue(FileSizeProperty);
            set => SetValue(FileSizeProperty, value);
        }

        // ── Constructor ──
        public ModelCard()
        {
            InitializeComponent();
            OnActionChanged(this, new DependencyPropertyChangedEventArgs(
                ActionProperty, null, Action));
        }
    }
}
