using BunBot.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Input;

namespace BunBot.ViewModels
{
    public class ModelCardViewModel : ObservableObject
    {
        private bool _isDownloading;
        private bool _isPaused;
        private bool _isAlreadyDownloaded;
        private double _downloadProgress;
        private string _downloadStatusText = string.Empty;

        public ModelMetadata? Model { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Rating { get; set; } = string.Empty;
        public string FileSize { get; set; } = string.Empty;

        public bool IsDownloading
        {
            get => _isDownloading;
            set => SetProperty(ref _isDownloading, value);
        }

        public bool IsPaused
        {
            get => _isPaused;
            set => SetProperty(ref _isPaused, value);
        }

        public bool IsAlreadyDownloaded
        {
            get => _isAlreadyDownloaded;
            set => SetProperty(ref _isAlreadyDownloaded, value);
        }

        public double DownloadProgress
        {
            get => _downloadProgress;
            set => SetProperty(ref _downloadProgress, value);
        }

        public string DownloadStatusText
        {
            get => _downloadStatusText;
            set => SetProperty(ref _downloadStatusText, value);
        }

        public ICommand? DeleteCommand { get; set; }
        public ICommand? DownloadCommand { get; set; }
        public ICommand? PauseDownloadCommand { get; set; }
        public ICommand? ResumeDownloadCommand { get; set; }
        public ICommand? CancelDownloadCommand { get; set; }
    }
}
