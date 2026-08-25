using System;
using System.Windows;
using System.Windows.Threading;

namespace ClientDiagnostics.Services;

public class DispatcherService : IDispatcherService
{
    private readonly Dispatcher _dispatcher;

    public DispatcherService()
    {
        // Бярэм бягучы UI-дыспетчар
        _dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
    }

    public void Invoke(Action action)
    {
        if (_dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            _dispatcher.Invoke(action);
        }
    }

    public void BeginInvoke(Action action)
    {
        _dispatcher.BeginInvoke(action);
    }
}