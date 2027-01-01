using BunBot.ViewModels;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BunBot.App.Views.Settings.SubPages
{
    public partial class DownloadModelsPage : UserControl
    {
        private const string ModelFinderUrl = "https://oussamaspring.github.io/BunBot/model-finder.html";
        private ObservableCollection<ModelCardViewModel> _allModels = [];

        public static readonly DependencyProperty ModelsProperty =
            DependencyProperty.Register(nameof(Models), typeof(ObservableCollection<ModelCardViewModel>),
                typeof(DownloadModelsPage), new PropertyMetadata(null, OnModelsChanged));

        public ObservableCollection<ModelCardViewModel> Models
        {
            get => (ObservableCollection<ModelCardViewModel>)GetValue(ModelsProperty);
            set => SetValue(ModelsProperty, value);
        }

        public static readonly DependencyProperty ShowDescriptionProperty =
            DependencyProperty.Register(nameof(ShowDescription), typeof(bool),
                typeof(DownloadModelsPage), new PropertyMetadata(true));

        public bool ShowDescription
        {
            get => (bool)GetValue(ShowDescriptionProperty);
            set => SetValue(ShowDescriptionProperty, value);
        }

        private static void OnModelsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var page = (DownloadModelsPage)d;
            if (e.OldValue is INotifyCollectionChanged oldCollection)
                oldCollection.CollectionChanged -= page.OnCollectionChanged;

            var list = e.NewValue as ObservableCollection<ModelCardViewModel> ?? [];
            if (list is INotifyCollectionChanged newCollection)
                newCollection.CollectionChanged += page.OnCollectionChanged;

            page._allModels = list;
            page.ApplyFilter();
        }

        public DownloadModelsPage()
        {
            InitializeComponent();
            UpdateCountLabel(0);
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ClearButton.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Collapsed : Visibility.Visible;
            ApplyFilter();
        }

        private void ClearSearch_Click(object sender, MouseButtonEventArgs e)
        {
            SearchBox.Text = string.Empty;
        }

        private void OpenModelFinder_Click(object sender, RoutedEventArgs e)
            => OpenModelFinder();

        private void OpenModelFinder_Click(object sender, MouseButtonEventArgs e)
            => OpenModelFinder();

        private void DismissModelFinderBanner_Click(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            ModelFinderBanner.Visibility = Visibility.Collapsed;
        }

        private static void OpenModelFinder()
        {
            try
            {
                Process.Start(new ProcessStartInfo(ModelFinderUrl)
                {
                    UseShellExecute = true
                });
            }
            catch
            {
                // Ignore browser launch failures
            }
        }

        private void ApplyFilter()
        {
            var query = SearchBox.Text.Trim();
            var filtered = string.IsNullOrEmpty(query)
                ? _allModels
                : new ObservableCollection<ModelCardViewModel>(
                    _allModels.Where(m => m.Name.Contains(query, StringComparison.OrdinalIgnoreCase)));

            ModelsList.ItemsSource = filtered;
            UpdateCountLabel(filtered.Count);
        }

        private void UpdateCountLabel(int count)
        {
            CountLabel.Text = $"{count} model{(count == 1 ? "" : "s")}";
        }
    }
}
