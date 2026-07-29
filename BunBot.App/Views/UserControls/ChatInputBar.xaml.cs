using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace BunBot.App.Views.UserControls
{
    public partial class ChatInputBar : UserControl
    {

        private bool _isExpanded = false;

        private readonly double _maxTextHeight;
        public string Text => TextBox.Text;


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

        #endregion

        #region Text & Layout Events
        private static void OnPlaceholderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ChatInputBar)d;

            control.PlaceholderText.Text = (string)e.NewValue;
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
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
                    Grid.SetRow(TextContainer, 0);
                    Grid.SetColumn(TextContainer, 0);
                    Grid.SetColumnSpan(TextContainer, 3);
                }
                else
                {
                    Grid.SetRow(TextContainer, 1);
                    Grid.SetColumn(TextContainer, 1);
                    Grid.SetColumnSpan(TextContainer, 1);
                }

                //if (TextBox.ActualHeight >= TextBox.MaxHeight - 1)
                //{
                //    TextBox.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                //}
                //else
                //{
                //    TextBox.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
                //}

            }, DispatcherPriority.Background);
        }



        #endregion

        #region Commands
        private void TextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers != ModifierKeys.Shift)
            {
                e.Handled = true;

                if (SendCommand?.CanExecute(null) == true)
                    SendCommand.Execute(null);

            }
        }

        #endregion
    }
}
