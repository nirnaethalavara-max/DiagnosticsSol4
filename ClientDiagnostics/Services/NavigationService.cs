using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using ClientDiagnostics.ViewModels;
using Microsoft.Extensions.Logging;

namespace ClientDiagnostics.Services;

public class NavigationService : INavigationService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IApplicationState _appState;
    private readonly ILogger<NavigationService> _logger;

    // Стэк для захоўвання гісторыі навігацыі
    private readonly Stack<ObservableObject> _history = new();

    public NavigationService(IServiceProvider serviceProvider,
                             IApplicationState appState,
                             ILogger<NavigationService> logger)
    {
        _serviceProvider = serviceProvider;
        _appState = appState;
        _logger = logger;
    }

    public void NavigateTo<TViewModel>() where TViewModel : ObservableObject
    {
        var vm = _serviceProvider.GetRequiredService<TViewModel>();

        // ВЫПРАЎЛЕННЕ АРХІТЭКТУРЫ: Калі мы пераходзім на галоўны экран пацыентаў, 
        // мы сціраем мінулую гісторыю (лагін/рэгістрацыю), каб стэк пачынаўся з чыстага ліста.
        if (typeof(TViewModel) == typeof(PatientsListViewModel))
        {
            _history.Clear();
        }
        else if (_appState.CurrentViewModel != null)
        {
            _history.Push(_appState.CurrentViewModel);
        }

        _appState.CurrentViewModel = vm;
        _logger.LogInformation("Навігацыя на {ViewModel}", typeof(TViewModel).Name);
        UpdateHeaderVisibility(vm);
    }

    public void NavigateTo<TViewModel>(Action<TViewModel>? onNavigated) where TViewModel : ObservableObject
    {
        var vm = _serviceProvider.GetRequiredService<TViewModel>();

        // ВЫПРАЎЛЕННЕ АРХІТЭКТУРЫ: Тут таксама правяраем на асноўны экран
        if (typeof(TViewModel) == typeof(PatientsListViewModel))
        {
            _history.Clear();
        }
        else if (_appState.CurrentViewModel != null)
        {
            _history.Push(_appState.CurrentViewModel);
        }

        onNavigated?.Invoke(vm);
        _appState.CurrentViewModel = vm;
        _logger.LogInformation("Навігацыя на {ViewModel} з ініцыялізацыяй", typeof(TViewModel).Name);
        UpdateHeaderVisibility(vm);
    }

    public void GoBack()
    {
        if (_history.Count > 0)
        {
            var previousVm = _history.Pop();
            _appState.CurrentViewModel = previousVm;
            _logger.LogInformation("Вяртанне назад на {ViewModel}", previousVm.GetType().Name);
            UpdateHeaderVisibility(previousVm);
        }
        else
        {
            // Калі стэк пусты, значыць мы на галоўным экране (спісе пацыентаў) 
            // і вяртацца далей няма куды. Нічога не робім альбо пакідаем бягучы экран.
            _logger.LogWarning("Гісторыя навігацыі пустая. Вяртанне немагчыма.");
        }
    }

    private void UpdateHeaderVisibility(ObservableObject vm)
    {
        _appState.IsHeaderVisible = !(vm is LoginViewModel || vm is RegisterViewModel);
    }
}
