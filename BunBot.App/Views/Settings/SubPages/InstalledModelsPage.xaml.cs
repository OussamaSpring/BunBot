using BunBot.ViewModels;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;

namespace BunBot.App.Views.Settings.SubPages
{
    public partial class InstalledModelsPage : UserControl
    {
        public static readonly DependencyProperty ModelsProperty =
            DependencyProperty.Register(nameof(Models), typeof(ObservableCollection<ModelCardViewModel>),
                typeof(InstalledModelsPage), new PropertyMetadata(null, OnModelsChanged));

        public ObservableCollection<ModelCardViewModel> Models
        {
            get => (ObservableCollection<ModelCardViewModel>)GetValue(ModelsProperty);
            set => SetValue(ModelsProperty, value);
        }

        public static readonly DependencyProperty ShowDescriptionProperty =
            DependencyProperty.Register(nameof(ShowDescription), typeof(bool),
                typeof(InstalledModelsPage), new PropertyMetadata(true));

        public bool ShowDescription
        {
            get => (bool)GetValue(ShowDescriptionProperty);
            set => SetValue(ShowDescriptionProperty, value);
        }

        private static void OnModelsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var page = (InstalledModelsPage)d;
            if (e.OldValue is INotifyCollectionChanged oldCollection)
                oldCollection.CollectionChanged -= page.OnCollectionChanged;

            var list = e.NewValue as ObservableCollection<ModelCardViewModel>;
            if (list is INotifyCollectionChanged newCollection)
                newCollection.CollectionChanged += page.OnCollectionChanged;

            page.ModelsList.ItemsSource = list;
            page.UpdateCountLabel(list?.Count ?? 0);
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            UpdateCountLabel(Models?.Count ?? 0);
        }

        private void UpdateCountLabel(int count)
        {
            CountLabel.Text = $"{count} model{(count == 1 ? "" : "s")}";
        }

        public InstalledModelsPage()
        {
            InitializeComponent();
            UpdateCountLabel(0);
        }
    }
}
