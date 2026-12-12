using System.Windows.Controls;

namespace BunBot.App.Views.Dialogs;

public partial class DeleteInstalledModelDialog : UserControl
{
    public DeleteInstalledModelDialog(string modelName)
    {
        InitializeComponent();
        MessageText.Text = $"Are you sure you want to delete {modelName} from your installed models? This action cannot be undone.";
    }
}
