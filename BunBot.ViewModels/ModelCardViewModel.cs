using System.Windows.Input;

namespace BunBot.ViewModels
{
    public class ModelCardViewModel
    {
        public string Name { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Rating { get; set; } = string.Empty;
        public string FileSize { get; set; } = string.Empty;
        public ICommand? DeleteCommand { get; set; }
        public ICommand? DownloadCommand { get; set; }
    }
}
