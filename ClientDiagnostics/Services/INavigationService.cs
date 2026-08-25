using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClientDiagnostics.Services
{
    public interface INavigationService
    {
        void NavigateTo<TViewModel>() where TViewModel : ObservableObject;
        void NavigateTo<TViewModel>(Action<TViewModel>? onNavigated) where TViewModel : ObservableObject;
        void GoBack();
    }
}
