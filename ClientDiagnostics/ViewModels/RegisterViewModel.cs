using System;
using System.Threading.Tasks;
using ClientDiagnostics.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClientDiagnostics.ViewModels;

public partial class RegisterViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly INavigationService _navigationService;
    private readonly IDialogService _dialogService; // Дадалі сэрвіс

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RegisterCommand))]
    private string _fullName = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RegisterCommand))]
    private string _username = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RegisterCommand))]
    private bool _isLoading;

    // Канструктар прымае 3 сэрвісы
    public RegisterViewModel(
        IAuthService authService,
        INavigationService navigationService,
        IDialogService dialogService)
    {
        _authService = authService;
        _navigationService = navigationService;
        _dialogService = dialogService;
    }

    [RelayCommand]
    private void BackToLogin()
    {
        _navigationService.GoBack();
    }

    [RelayCommand(CanExecute = nameof(CanRegister))]
    private async Task RegisterAsync(object? parameter)
    {
        // Чакаем інтэрфейс, а не PasswordBox!
        if (parameter is not IPasswordProvider passwordProvider) return;

        string actualPassword = passwordProvider.GetPassword();
        if (string.IsNullOrWhiteSpace(FullName) || string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(actualPassword))
        {
            _dialogService.ShowWarning("Запоўніце ўсе палі!", "Папярэджанне");
            return;
        }

        try
        {
            IsLoading = true;

            bool success = await _authService.RegisterAsync(Username, actualPassword, FullName);

            if (success)
            {
                _dialogService.ShowWarning("Рэгістрацыя паспяховая! Роля 'Доктар' прысвоена аўтаматычна.", "Поспех");

                // Вяртаемся на экран уваходу і перадаем лагін у callback
                _navigationService.NavigateTo<LoginViewModel>(vm => vm.Username = Username);
            }
            else
            {
                _dialogService.ShowError("Не ўдалося зарэгістравацца. Магчыма, гэты лагін ужо заняты альбо сервер недаступны.", "Памылка");
            }
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Памылка сувязі з серверам: {ex.Message}", "Памылка сеткі");
        }
        finally
        {
            IsLoading = false;
            passwordProvider.Clear(); // Ачышчаем пароль
        }
    }

    private bool CanRegister() => !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(FullName) && !IsLoading;
}
