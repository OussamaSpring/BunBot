using System.Windows;
using System.Windows.Controls;

namespace BunBot.App.Views.Settings.Tabs
{
    /// <summary>
    /// Interaction logic for DataTab.xaml
    /// </summary>
    public partial class DataTab : UserControl
    {
        public DataTab()
        {
            InitializeComponent();
        }

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            // TODO: implement export logic
        }

        private void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            // TODO: implement import logic
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            // TODO: implement delete all chats logic (confirm before deleting)
        }
    }
}
