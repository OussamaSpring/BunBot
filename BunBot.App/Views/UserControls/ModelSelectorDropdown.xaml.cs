using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BunBot.App.Views.UserControls
{
    /// <summary>
    /// Interaction logic for ModelSelectorDropdown.xaml
    /// </summary>
    public class ModelItem
    {
        public string Name { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
    }

    public partial class ModelSelectorDropdown : UserControl
    {
        // ──────────────────────────────────────────────
        //  Dependency Properties
        // ──────────────────────────────────────────────

        /// <summary>
        /// The list of available models shown in the dropdown.
        /// </summary>
        public static readonly DependencyProperty ModelsProperty =
            DependencyProperty.Register(
                nameof(Models),
                typeof(ObservableCollection<ModelItem>),
                typeof(ModelSelectorDropdown),
                new PropertyMetadata(null, OnModelsChanged));

        public ObservableCollection<ModelItem> Models
        {
            get => (ObservableCollection<ModelItem>)GetValue(ModelsProperty);
            set => SetValue(ModelsProperty, value);
        }

        /// <summary>
        /// The currently selected model.
        /// </summary>
        public static readonly DependencyProperty SelectedModelProperty =
            DependencyProperty.Register(
                nameof(SelectedModel),
                typeof(ModelItem),
                typeof(ModelSelectorDropdown),
                new FrameworkPropertyMetadata(null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnSelectedModelChanged));

        public ModelItem? SelectedModel
        {
            get => (ModelItem?)GetValue(SelectedModelProperty);
            set => SetValue(SelectedModelProperty, value);
        }

        /// <summary>
        /// When true: chevron hidden, click disabled.
        /// Set this once the first message is sent.
        /// </summary>
        public static readonly DependencyProperty IsLockedProperty =
            DependencyProperty.Register(
                nameof(IsLocked),
                typeof(bool),
                typeof(ModelSelectorDropdown),
                new PropertyMetadata(false, OnIsLockedChanged));

        public bool IsLocked
        {
            get => (bool)GetValue(IsLockedProperty);
            set => SetValue(IsLockedProperty, value);
        }

        // ──────────────────────────────────────────────
        //  Constructor
        // ──────────────────────────────────────────────
        public ModelSelectorDropdown()
        {
            InitializeComponent();
        }

        // ──────────────────────────────────────────────
        //  Property callbacks
        // ──────────────────────────────────────────────
        private static void OnModelsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ModelSelectorDropdown)d;
            control.ModelList.ItemsSource = e.NewValue as ObservableCollection<ModelItem>;
        }

        private static void OnSelectedModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ModelSelectorDropdown)d;
            var model = e.NewValue as ModelItem;

            // Update trigger label
            control.ModelNameText.Text = model?.Name ?? string.Empty;

            // Sync list selection without re-triggering SelectionChanged
            control.ModelList.SelectionChanged -= control.ModelList_SelectionChanged;
            control.ModelList.SelectedItem = model;
            control.ModelList.SelectionChanged += control.ModelList_SelectionChanged;
        }

        private static void OnIsLockedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ModelSelectorDropdown)d;
            bool locked = (bool)e.NewValue;

            // Hide chevron and remove pointer cursor when locked
            control.ChevronIcon.Visibility = locked ? Visibility.Collapsed : Visibility.Visible;
            control.TriggerBorder.Cursor = locked ? Cursors.Arrow : Cursors.Hand;
        }

        // ──────────────────────────────────────────────
        //  Trigger interactions
        // ──────────────────────────────────────────────
        private void Trigger_Click(object sender, MouseButtonEventArgs e)
        {
            if (IsLocked) return;
            ModelPopup.IsOpen = !ModelPopup.IsOpen;
        }

        private void Trigger_MouseEnter(object sender, MouseEventArgs e)
        {
            if (IsLocked) return;
            TriggerBorder.Background = new SolidColorBrush(Color.FromArgb(0x0A, 0, 0, 0));
        }

        private void Trigger_MouseLeave(object sender, MouseEventArgs e)
        {
            TriggerBorder.Background = Brushes.Transparent;
        }

        // ──────────────────────────────────────────────
        //  List selection
        // ──────────────────────────────────────────────
        private void ModelList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ModelList.SelectedItem is not ModelItem selected) return;

            SelectedModel = selected;
            ModelPopup.IsOpen = false;
        }
    }
}
