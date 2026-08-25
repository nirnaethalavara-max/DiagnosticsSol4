using System;
using System.IdentityModel.Tokens.Jwt;
using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Messages;
using ClientDiagnostics.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;

namespace ClientDiagnostics.ViewModels;

public partial class MainViewModel : ObservableObject, IRecipient<UserSessionChangedMessage>,
    IRecipient<ForceLogoutMessage>
{
    private readonly ITokenStorage _tokenStorage;
    private readonly IUserSession _userSession;
    private readonly ISessionManager _sessionManager;
    private readonly INavigationService _navigationService;
    private readonly IApplicationState _appState;
    private readonly ILogger<MainViewModel> _logger;

    // Вылічаныя ўласцівасці (абнаўляюцца праз OnPropertyChanged)
    public bool IsAdmin => !string.IsNullOrEmpty(CurrentUserRole) &&
                           CurrentUserRole.Equals("Адміністратар", StringComparison.OrdinalIgnoreCase);

    public bool IsAdminOrHeadDoctor => !string.IsNullOrEmpty(CurrentUserRole) &&
                                       (CurrentUserRole.Equals("Адміністратар", StringComparison.OrdinalIgnoreCase) ||
                                        CurrentUserRole.Equals("Галоўны ўрач", StringComparison.OrdinalIgnoreCase));

    // Уласцівасці, якія перадаюць значэнні з _appState
    public ObservableObject CurrentViewModel
    {
        get => _appState.CurrentViewModel;
        set => _appState.CurrentViewModel = value;
    }

    public bool IsHeaderVisible
    {
        get => _appState.IsHeaderVisible;
        set => _appState.IsHeaderVisible = value;
    }

    [ObservableProperty]
    private string _currentUserName = string.Empty;

    [ObservableProperty]
    private string _currentUserRole = string.Empty;

    public MainViewModel(
       ITokenStorage tokenStorage,
       IUserSession userSession,
       ISessionManager sessionManager,
       INavigationService navigationService,
       IApplicationState appState,
       ILogger<MainViewModel> logger)
    {
        _tokenStorage = tokenStorage;
        _userSession = userSession;
        _sessionManager = sessionManager;
        _navigationService = navigationService;
        _appState = appState;
        _logger = logger;

        WeakReferenceMessenger.Default.Register<UserSessionChangedMessage>(this);
        WeakReferenceMessenger.Default.Register<ForceLogoutMessage>(this);

        _appState.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(IApplicationState.CurrentViewModel))
                OnPropertyChanged(nameof(CurrentViewModel));
            else if (e.PropertyName == nameof(IApplicationState.IsHeaderVisible))
                OnPropertyChanged(nameof(IsHeaderVisible));
        };

        TryAutoLogin();
    }

    // Апрацоўка змены сесіі (пры ўваходзе)
    public void Receive(UserSessionChangedMessage message)
    {
        CurrentUserName = message.Value.FullName;
        CurrentUserRole = message.Value.RoleName;

        // Прымусова абнаўляем вылічаныя ўласцівасці
        OnPropertyChanged(nameof(IsAdmin));
        OnPropertyChanged(nameof(IsAdminOrHeadDoctor));

        System.Diagnostics.Debug.WriteLine($"[DEBUG] Мэсэнджэр прыняў ролю: '{CurrentUserRole}'");
    }

    private void UpdateUserInfo()
    {
        CurrentUserName = _userSession.FullName;
        CurrentUserRole = _userSession.RoleName;

        OnPropertyChanged(nameof(IsAdmin));
        OnPropertyChanged(nameof(IsAdminOrHeadDoctor));

        System.Diagnostics.Debug.WriteLine($"[AUTH DIAGNOSTIC] Роля карыстальніка з сесіі: '{CurrentUserRole}'");
    }

    // Прымусовы выхад (401)
    public void Receive(ForceLogoutMessage message)
    {
        _tokenStorage.ClearToken();
        _sessionManager.ClearSession();

        CurrentUserName = string.Empty;
        CurrentUserRole = string.Empty;

        OnPropertyChanged(nameof(IsAdmin));
        OnPropertyChanged(nameof(IsAdminOrHeadDoctor));

        _navigationService.NavigateTo<LoginViewModel>();
        _logger.LogWarning("Прымусовы выхад: {Reason}", message.Value);
    }

    private void TryAutoLogin()
    {
        _logger.LogInformation("Спроба аўтаматычнага ўваходу");
        string? token = _tokenStorage.GetToken();

        if (string.IsNullOrEmpty(token))
        {
            _navigationService.NavigateTo<LoginViewModel>();
            return;
        }

        try
        {
            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(token);

            if (jwtToken.ValidTo < DateTime.UtcNow)
            {
                _tokenStorage.ClearToken();
                _sessionManager.ClearSession();
                _navigationService.NavigateTo<LoginViewModel>();
                return;
            }

            _sessionManager.UpdateSessionFromToken(token);
            UpdateUserInfo();

            _navigationService.NavigateTo<PatientsListViewModel>();
            _logger.LogInformation("Аўта-ўваход паспяховы для {User}", _userSession.FullName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Памылка аўта-ўваходу");
            _tokenStorage.ClearToken();
            _sessionManager.ClearSession();
            _navigationService.NavigateTo<LoginViewModel>();
        }
    }

    [RelayCommand]
    private void Logout()
    {
        _tokenStorage.ClearToken();
        _sessionManager.ClearSession();

        CurrentUserName = string.Empty;
        CurrentUserRole = string.Empty;

        OnPropertyChanged(nameof(IsAdmin));
        OnPropertyChanged(nameof(IsAdminOrHeadDoctor));

        _navigationService.NavigateTo<LoginViewModel>();
        _logger.LogInformation("Карыстальнік выйшаў з сістэмы");
    }

    [RelayCommand]
    private void NavigateAdmin()
    {
        _navigationService.NavigateTo<AdminViewModel>();
    }

    [RelayCommand]
    private void NavigateAuditLogs()
    {
        _navigationService.NavigateTo<AuditLogViewModel>();
    }
}