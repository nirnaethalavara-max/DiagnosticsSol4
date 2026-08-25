using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClientDiagnostics.ViewModels
{
    public partial class AuditLogViewModel : ObservableObject
    {
        private readonly IAuditApi _auditApi;
        private readonly IDialogService _dialogService;
        private readonly INavigationService _navigationService;

        [ObservableProperty]
        private ObservableCollection<AuditLogDto> _logs = new();

        [ObservableProperty]
        private bool _isLoading;

        public AuditLogViewModel(
            IAuditApi auditApi,
            IDialogService dialogService,
            INavigationService navigationService)
        {
            _auditApi = auditApi;
            _dialogService = dialogService;
            _navigationService = navigationService;
            _ = LoadLogsAsync();
        }

        private async Task LoadLogsAsync()
        {
            try
            {
                IsLoading = true;
                Logs.Clear();

                var logs = await _auditApi.GetAuditLogsAsync();
                if (logs != null)
                {
                    foreach (var log in logs)
                        Logs.Add(log);
                }
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"Памылка загрузкі логаў: {ex.Message}", "Памылка");
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private void GoBack()
        {
            _navigationService.GoBack();
        }

        [RelayCommand]
        private async Task RefreshLogsAsync()
        {
            await LoadLogsAsync();
        }
    }
}