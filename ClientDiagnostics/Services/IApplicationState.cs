using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClientDiagnostics.Services;

public interface IApplicationState : INotifyPropertyChanged
{
    ObservableObject CurrentViewModel { get; set; }
    bool IsHeaderVisible { get; set; }
}