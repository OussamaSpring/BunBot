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
            var card = (ModelCard)d;
            var action = (ModelCardAction)e.NewValue;

            card.DeleteBtn.Visibility = action == ModelCardAction.Delete ? Visibility.Visible : Visibility.Collapsed;
            card.DownloadBtn.Visibility = action == ModelCardAction.Download ? Visibility.Visible : Visibility.Collapsed;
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
