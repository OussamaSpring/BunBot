using BunBot.Models;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace BunBot.App.Views.UserControls
{
    public partial class ModelSelectorDropdown : UserControl
    {
        // ──────────────────────────────────────────────
        //  Dependency Properties
        // ──────────────────────────────────────────────

        public static readonly DependencyProperty ModelsProperty =
            DependencyProperty.Register(
                nameof(Models),
                typeof(ObservableCollection<ModelMetadata>),
                typeof(ModelSelectorDropdown),
                new PropertyMetadata(null, OnModelsChanged));

        public ObservableCollection<ModelMetadata> Models
        {
            get => (ObservableCollection<ModelMetadata>)GetValue(ModelsProperty);
            set => SetValue(ModelsProperty, value);
        }

        public static readonly DependencyProperty SelectedModelProperty =
            DependencyProperty.Register(
                nameof(SelectedModel),
                typeof(ModelMetadata),
                typeof(ModelSelectorDropdown),
                new FrameworkPropertyMetadata(null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnSelectedModelChanged));

        public ModelMetadata? SelectedModel
        {
            get => (ModelMetadata?)GetValue(SelectedModelProperty);
            set => SetValue(SelectedModelProperty, value);
        }

        public static readonly DependencyProperty SelectModelCommandProperty =
            DependencyProperty.Register(
                nameof(SelectModelCommand),
                typeof(ICommand),
                typeof(ModelSelectorDropdown),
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
                typeof(ModelSelectorDropdown),
                new PropertyMetadata(null));

        public ICommand? AddModelCommand
        {
            get => (ICommand?)GetValue(AddModelCommandProperty);
            set => SetValue(AddModelCommandProperty, value);
        }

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

        public ModelSelectorDropdown()
        {
            InitializeComponent();
            ModelPopup.CustomPopupPlacementCallback = PlacePopup;
            ModelPopup.Opened += (_, _) =>
            {
                UpdateEmptyState();
                SyncListSelection(SelectedModel);
            };
        }

        private static CustomPopupPlacement[] PlacePopup(Size popupSize, Size targetSize, Point offset)
        {
            // Align visible card left edge (after 10px shadow margin) flush with TriggerBorder left edge
            return new[]
            {
                new CustomPopupPlacement(new Point(-10, targetSize.Height + 2), PopupPrimaryAxis.Horizontal),
                new CustomPopupPlacement(new Point(-10, -popupSize.Height - 2), PopupPrimaryAxis.Horizontal)
            };
        }

        private static void OnModelsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ModelSelectorDropdown)d;
            if (e.OldValue is INotifyCollectionChanged oldCollection)
                oldCollection.CollectionChanged -= control.OnModelsCollectionChanged;

            if (e.NewValue is INotifyCollectionChanged newCollection)
                newCollection.CollectionChanged += control.OnModelsCollectionChanged;

            control.ModelList.ItemsSource = e.NewValue as ObservableCollection<ModelMetadata>;
            control.UpdateEmptyState();
            control.SyncListSelection(control.SelectedModel);
        }

        private void OnModelsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
            => UpdateEmptyState();

        private void UpdateEmptyState()
        {
            bool isEmpty = Models == null || Models.Count == 0;
            ModelList.Visibility = isEmpty ? Visibility.Collapsed : Visibility.Visible;
            EmptyStatePanel.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
            AddModelSeparator.Visibility = isEmpty ? Visibility.Collapsed : Visibility.Visible;
        }

        private void AddModelButton_Click(object sender, RoutedEventArgs e)
        {
            ModelPopup.IsOpen = false;
            if (AddModelCommand?.CanExecute(null) == true)
                AddModelCommand.Execute(null);
        }

        private static void OnSelectedModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ModelSelectorDropdown)d;
            var model = e.NewValue as ModelMetadata;

            control.ModelNameText.Text = model?.Name ?? "Select a model";
            control.SyncListSelection(model);
        }

        private void SyncListSelection(ModelMetadata? model)
        {
            ModelList.SelectionChanged -= ModelList_SelectionChanged;
            ModelList.SelectedItem = model != null
                ? ModelList.Items.OfType<ModelMetadata>().FirstOrDefault(m => m.Id == model.Id) ?? model
                : null;
            ModelList.SelectionChanged += ModelList_SelectionChanged;
        }

        private static void OnIsLockedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ModelSelectorDropdown)d;
            bool locked = (bool)e.NewValue;

            control.ChevronIcon.Visibility = locked ? Visibility.Collapsed : Visibility.Visible;
            control.TriggerBorder.Cursor = locked ? Cursors.Arrow : Cursors.Hand;
        }

        private void Trigger_Click(object sender, MouseButtonEventArgs e)
        {
            if (IsLocked) return;
            ModelPopup.IsOpen = !ModelPopup.IsOpen;
        }

        private void Trigger_MouseEnter(object sender, MouseEventArgs e)
        {
            if (IsLocked) return;
            TriggerBorder.Background = (Brush)FindResource("SurfaceContainerHighBrush");
        }

        private void Trigger_MouseLeave(object sender, MouseEventArgs e)
        {
            TriggerBorder.Background = Brushes.Transparent;
        }

        private void ModelList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ModelList.SelectedItem is not ModelMetadata selected) return;

            SelectedModel = selected;
            if (SelectModelCommand?.CanExecute(selected) == true)
                SelectModelCommand.Execute(selected);

            ModelPopup.IsOpen = false;
        }
    }
}
