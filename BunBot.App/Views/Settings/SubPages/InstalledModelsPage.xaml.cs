using BunBot.ViewModels;
using System.Collections.ObjectModel;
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

        private static void OnModelsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var page = (InstalledModelsPage)d;
            var list = e.NewValue as ObservableCollection<ModelCardViewModel>;

            page.ModelsList.ItemsSource = list;
            page.CountLabel.Text = list is null ? string.Empty
                : $"{list.Count} model{(list.Count == 1 ? "" : "s")}";
        }

        public InstalledModelsPage()
        {
            InitializeComponent();
        }
    }
}
