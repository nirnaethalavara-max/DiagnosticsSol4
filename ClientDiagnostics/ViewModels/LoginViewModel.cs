using System;
using System.Threading.Tasks;
using ClientDiagnostics.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClientDiagnostics.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService; // Новы сэрвіс

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private string _username = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private bool _isLoading;

    public LoginViewModel(
        IAuthService authService,
        INavigationService navigationService,
        IDialogService dialogService)
    {
        _authService = authService;
        _navigationService = navigationService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    private void OpenRegister()
    {
        _navigationService.NavigateTo<RegisterViewModel>();
    }

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync(object? parameter)
    {
        if (parameter is not IPasswordProvider passwordProvider) return;

        string actualPassword = passwordProvider.GetPassword();
        if (string.IsNullOrEmpty(actualPassword) || string.IsNullOrEmpty(Username)) return;

        try
        {
            IsLoading = true;
            bool success = await _authService.LoginAsync(Username, actualPassword);

            if (success)
            {
                _navigationService.NavigateTo<PatientsListViewModel>();
            }
            else
            {
                // Замест MessageBox.Show
                _dialogService.ShowWarning("Няправільны лагін або пароль!", "Памылка ўваходу");
            }
        }
        catch (Exception ex)
        {
            // Замест MessageBox.Show
            _dialogService.ShowError(ex.Message, "Памылка сеткі");
        }
        finally
        {
            IsLoading = false;
            passwordProvider.Clear(); // Ачышчаем пароль праз інтэрфейс
        }
    }

    private bool CanLogin() => !string.IsNullOrEmpty(Username) && !IsLoading;
}
