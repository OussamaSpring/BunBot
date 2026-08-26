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
            // TODO: Change the LinkedIn link to the actual profile link of the developer
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://www.linkedin.com/in/oussama-az/")
            {
                UseShellExecute = true
            });
        }
        private void GitHubLabel_Click(object sender, MouseButtonEventArgs e)
        {
            // TODO: Change the GitHub link to the actual repository link of the project
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://github.com/OussamaSpring")
            {
                UseShellExecute = true
            });
        }
    }
}
