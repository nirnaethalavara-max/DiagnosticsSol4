using System;

namespace ClientDiagnostics.Services;

public interface IDispatcherService
{
    /// <summary>
    /// Выконвае дзеянне ў UI-потоку (асинхронна)
    /// </summary>
    void Invoke(Action action);

    /// <summary>
    /// Выконвае дзеянне ў UI-потоку (асинхронна) з чаканнем
    /// </summary>
    void BeginInvoke(Action action);
}