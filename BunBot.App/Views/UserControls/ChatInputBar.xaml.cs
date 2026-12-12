using System.Collections;
using System.Collections.Specialized;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace BunBot.App.Views.UserControls
{
    public partial class ChatInputBar : UserControl
    {
        private bool _isExpanded = false;
        private bool _updatingText;
        private readonly double _maxTextHeight;


        public ChatInputBar()
        {
            InitializeComponent();

            _maxTextHeight =
                (TextBox.FontSize * 1.35 * 7) +
                TextBox.Padding.Top +
                TextBox.Padding.Bottom;

            TextBox.MaxHeight = _maxTextHeight;

            UpdatePlaceholder();
        }


        #region Dependency Properties


        public static readonly DependencyProperty TextProperty =
            DependencyProperty.Register(
                nameof(Text),
                typeof(string),
                typeof(ChatInputBar),
                new FrameworkPropertyMetadata(string.Empty,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnTextChanged));

        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        public static readonly DependencyProperty PlaceholderProperty =
            DependencyProperty.Register(
                nameof(Placeholder),
                typeof(string),
                typeof(ChatInputBar),
                new FrameworkPropertyMetadata("Ask anything...", OnPlaceholderChanged)
            );

        public string Placeholder
        {
            get => (string)GetValue(PlaceholderProperty);
            set => SetValue(PlaceholderProperty, value);
        }


        public static readonly DependencyProperty SendCommandProperty =
            DependencyProperty.Register(
                nameof(SendCommand),
                typeof(ICommand),
                typeof(ChatInputBar)
                );

        public ICommand? SendCommand
        {
            get => (ICommand?)GetValue(SendCommandProperty);
            set => SetValue(SendCommandProperty, value);
        }

        public static readonly DependencyProperty CancelCommandProperty =
            DependencyProperty.Register(
                nameof(CancelCommand),
                typeof(ICommand),
                typeof(ChatInputBar));

        public ICommand? CancelCommand
        {
            get => (ICommand?)GetValue(CancelCommandProperty);
            set => SetValue(CancelCommandProperty, value);
        }

        public static readonly DependencyProperty IsInferringProperty =
            DependencyProperty.Register(
                nameof(IsInferring),
                typeof(bool),
                typeof(ChatInputBar),
                new PropertyMetadata(false));

        public bool IsInferring
        {
            get => (bool)GetValue(IsInferringProperty);
            set => SetValue(IsInferringProperty, value);
        }

        public static readonly DependencyProperty AttachmentCommandProperty =
            DependencyProperty.Register(
                nameof(AttachmentCommand),
                typeof(ICommand),
                typeof(ChatInputBar)
                );

        public ICommand? AttachmentCommand
        {
            get => (ICommand?)GetValue(AttachmentCommandProperty);
            set => SetValue(AttachmentCommandProperty, value);
        }

        public static readonly DependencyProperty RemoveAttachmentCommandProperty =
            DependencyProperty.Register(
                nameof(RemoveAttachmentCommand),
                typeof(ICommand),
                typeof(ChatInputBar));

        public ICommand? RemoveAttachmentCommand
        {
            get => (ICommand?)GetValue(RemoveAttachmentCommandProperty);
            set => SetValue(RemoveAttachmentCommandProperty, value);
        }

        public static readonly DependencyProperty AttachmentsProperty =
            DependencyProperty.Register(
                nameof(Attachments),
                typeof(IEnumerable),
                typeof(ChatInputBar),
                new PropertyMetadata(null, OnAttachmentsChanged));

        public IEnumerable? Attachments
        {
            get => (IEnumerable?)GetValue(AttachmentsProperty);
            set => SetValue(AttachmentsProperty, value);
        }

        #endregion

        #region Text & Layout Events
        private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ChatInputBar)d;
            if (control._updatingText) return;

            var newText = e.NewValue as string ?? string.Empty;
            if (control.TextBox.Text != newText)
            {
                control._updatingText = true;
                control.TextBox.Text = newText;
                control._updatingText = false;
            }
        }

        private static void OnPlaceholderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ChatInputBar)d;

            control.PlaceholderText.Text = (string)e.NewValue;
        }

        private static void OnAttachmentsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ChatInputBar)d;
            if (e.OldValue is INotifyCollectionChanged oldCollection)
                oldCollection.CollectionChanged -= control.OnAttachmentsCollectionChanged;

            if (e.NewValue is INotifyCollectionChanged newCollection)
                newCollection.CollectionChanged += control.OnAttachmentsCollectionChanged;

            control.UpdateAttachmentsVisibility();
        }

        private void OnAttachmentsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
            => UpdateAttachmentsVisibility();

        private void UpdateAttachmentsVisibility()
        {
            bool hasAny = Attachments != null && Attachments.Cast<object>().Any();
            AttachmentsList.Visibility = hasAny ? Visibility.Visible : Visibility.Collapsed;
        }

        private void AttachmentChipText_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is TextBlock tb && tb.Tag is string path)
                tb.Text = Path.GetFileName(path);
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_updatingText)
            {
                _updatingText = true;
                Text = TextBox.Text;
                _updatingText = false;
                CommandManager.InvalidateRequerySuggested();
            }
            RefreshVisualState();
        }

        private void RefreshVisualState()
        {
            UpdatePlaceholder();
            UpdateLayoutForLineCount();
        }

        private void UpdatePlaceholder()
        {
            PlaceholderText.Visibility = string.IsNullOrEmpty(TextBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateLayoutForLineCount()
        {
            Dispatcher.BeginInvoke(() =>
            {
                if (!_isExpanded && TextBox.LineCount > 1)
                    _isExpanded = true;

                if (_isExpanded && string.IsNullOrEmpty(TextBox.Text))
                    _isExpanded = false;


                if (_isExpanded)
                {
                    Grid.SetRow(TextContainer, 1);
                    Grid.SetColumn(TextContainer, 0);
                    Grid.SetColumnSpan(TextContainer, 3);
                }
                else
                {
                    Grid.SetRow(TextContainer, 2);
                    Grid.SetColumn(TextContainer, 1);
                    Grid.SetColumnSpan(TextContainer, 1);
                }

            }, DispatcherPriority.Background);
        }



        #endregion

        #region Commands
        private void TextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers != ModifierKeys.Shift)
            {
                e.Handled = true;

                if (!IsInferring && SendCommand?.CanExecute(null) == true)
                    SendCommand.Execute(null);
            }
        }

        #endregion
    }
}
