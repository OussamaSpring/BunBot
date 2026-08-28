using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BunBot.App.Views.Settings.Tabs
{

    public partial class ModelsTab : UserControl
    {
        public static readonly RoutedEvent DownloadModelsRequestedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(DownloadModelsRequested),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(ModelsTab));

        public event RoutedEventHandler DownloadModelsRequested
        {
            add => AddHandler(DownloadModelsRequestedEvent, value);
            remove => RemoveHandler(DownloadModelsRequestedEvent, value);
        }


        public static readonly RoutedEvent InstalledModelsRequestedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(InstalledModelsRequested),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(ModelsTab));

        public event RoutedEventHandler InstalledModelsRequested
        {
            add => AddHandler(InstalledModelsRequestedEvent, value);
            remove => RemoveHandler(InstalledModelsRequestedEvent, value);
        }
        public ModelsTab()
        {
            InitializeComponent();
        }


        private void InstalledModels_Click(object sender, MouseButtonEventArgs e)
        {
            RaiseEvent(new RoutedEventArgs(InstalledModelsRequestedEvent));
        }

        private void DownloadModels_Click(object sender, MouseButtonEventArgs e)
        {
            RaiseEvent(new RoutedEventArgs(DownloadModelsRequestedEvent));
        }

    }
}
