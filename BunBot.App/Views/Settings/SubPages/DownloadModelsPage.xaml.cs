using BunBot.ViewModels;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace BunBot.App.Views.Settings.SubPages
{
    public partial class DownloadModelsPage : UserControl
    {
        private ObservableCollection<ModelCardViewModel> _allModels = [];

        public static readonly DependencyProperty ModelsProperty =
            DependencyProperty.Register(nameof(Models), typeof(ObservableCollection<ModelCardViewModel>),
                typeof(DownloadModelsPage), new PropertyMetadata(null, OnModelsChanged));

        public ObservableCollection<ModelCardViewModel> Models
        {
            get => (ObservableCollection<ModelCardViewModel>)GetValue(ModelsProperty);
            set => SetValue(ModelsProperty, value);
        }

        private static void OnModelsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var page = (DownloadModelsPage)d;
            var list = e.NewValue as ObservableCollection<ModelCardViewModel> ?? [];

            page._allModels = list;
            page.ModelsList.ItemsSource = list;
            page.UpdateCountLabel(list.Count);
        }

        public DownloadModelsPage()
        {
            InitializeComponent();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var query = SearchBox.Text.Trim().ToLower();
            var filtered = string.IsNullOrEmpty(query)
                ? _allModels
                : new ObservableCollection<ModelCardViewModel>(
                    _allModels.Where(m => m.Name.ToLower().Contains(query)));

            ModelsList.ItemsSource = filtered;
            UpdateCountLabel(filtered.Count);
        }

        private void UpdateCountLabel(int count)
        {
            CountLabel.Text = $"{count} model{(count == 1 ? "" : "s")}";
        }
    }
}
