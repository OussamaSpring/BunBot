using System.Windows.Controls;
using System.Windows.Input;

namespace BunBot.App.Views.Settings.Tabs
{
    /// <summary>
    /// Interaction logic for AboutTab.xaml
    /// </summary>
    public partial class AboutTab : UserControl
    {
        public AboutTab()
        {
            InitializeComponent();
        }

        private void ProfileCard_Click(object sender, MouseButtonEventArgs e)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://www.linkedin.com/in/oussama-az/")
            {
                UseShellExecute = true
            });
        }
    }
}
