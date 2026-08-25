using CommunityToolkit.Mvvm.ComponentModel;

namespace ClientDiagnostics.Services;

public class ApplicationState : ObservableObject, IApplicationState
{
    private ObservableObject _currentViewModel = null!;
    private bool _isHeaderVisible;

    public ObservableObject CurrentViewModel
    {
        get => _currentViewModel;
        set => SetProperty(ref _currentViewModel, value);
    }

    public bool IsHeaderVisible
    {
        get => _isHeaderVisible;
        set => SetProperty(ref _isHeaderVisible, value);
    }
}