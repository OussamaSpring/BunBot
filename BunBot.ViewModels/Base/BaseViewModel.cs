using CommunityToolkit.Mvvm.ComponentModel;

namespace BunBot.ViewModels.Base;

public abstract class BaseViewModel : ObservableObject
{
    private bool _isBusy;
    private string _busyMessage = string.Empty;

    public bool IsBusy
    {
        get => _isBusy;
        set => SetProperty(ref _isBusy, value);
    }

    public string BusyMessage
    {
        get => _busyMessage;
        set => SetProperty(ref _busyMessage, value);
    }

    protected void RunBusy(string message, Action action)
    {
        IsBusy = true;
        BusyMessage = message;
        try { action(); }
        finally { IsBusy = false; BusyMessage = string.Empty; }
    }

    protected async Task RunBusyAsync(string message, Func<Task> action)
    {
        IsBusy = true;
        BusyMessage = message;
        try { await action(); }
        finally { IsBusy = false; BusyMessage = string.Empty; }
    }
}