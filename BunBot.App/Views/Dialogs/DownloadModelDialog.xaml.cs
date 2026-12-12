using System.Windows.Controls;

namespace BunBot.App.Views.Dialogs;

public partial class DownloadModelDialog : UserControl
{
    public DownloadModelDialog(string modelName, string parameterSize, string fileSize)
    {
        InitializeComponent();
        var paramPart = string.IsNullOrWhiteSpace(parameterSize) ? string.Empty : $" ({parameterSize})";
        var sizePart = string.IsNullOrWhiteSpace(fileSize) ? string.Empty : $" ({fileSize})";
        MessageText.Text =
            $"You are about to download {modelName}{paramPart}{sizePart}. Ensure you have enough storage space and a stable internet connection.";
    }
}
