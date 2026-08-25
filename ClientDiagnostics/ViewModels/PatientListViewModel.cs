using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Diagnostics.Shared.AuthDto;
using Microsoft.Extensions.DependencyInjection;
using ScottPlot;

namespace ClientDiagnostics.ViewModels
{
    public partial class PatientsListViewModel : ObservableObject
    {
        private readonly IPatientService _patientService;
        private readonly IUserSession _userSession;
        private readonly IDialogService _dialogService;
        private readonly INavigationService _navigationService;
        private readonly IServiceProvider _serviceProvider; // <-- ДАДАЦЬ
        private ICollectionView? _patientsView;
        private CancellationTokenSource? _graphCts;
        private List<PatientLookupDto> _cachedVisits = new();
        private CancellationTokenSource? _loadCts;

        private readonly ObservableCollection<PatientLookupDto> _allPatients = new();
        private Action<PatientLookupDto>? _onPatientSelected;

        // ============================================================
        // УЛАСЦІВАСЦІ
        // ============================================================
        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private DateTime? _startDate;

        [ObservableProperty]
        private DateTime? _endDate;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private PatientLookupDto? _selectedPatient;

        [ObservableProperty]
        private bool _isAdmin;

        public Plot GlobalStatsPlot { get; } = new();

        public IEnumerable<PatientLookupDto> UniquePatients => _patientsView?
            .Cast<PatientLookupDto>()
            .ToList() ?? Enumerable.Empty<PatientLookupDto>();

        // ============================================================
        // КАНСТРУКТАР
        // ============================================================
        public PatientsListViewModel(
            IPatientService patientService,
            IUserSession userSession,
            IDialogService dialogService,
            INavigationService navigationService,
            IServiceProvider serviceProvider) // <-- ДАДАЦЬ
        {
            _patientService = patientService;
            _userSession = userSession;
            _dialogService = dialogService;
            _navigationService = navigationService;
            _serviceProvider = serviceProvider; // <-- ЗАХОЎВАЕМ

            _patientsView = CollectionViewSource.GetDefaultView(_allPatients);
            _patientsView.Filter = FilterPatients;

            if (_patientsView is ListCollectionView listCollectionView)
            {
                listCollectionView.CustomSort = new NaturalPatientComparer();
            }
        }

        partial void OnSelectedPatientChanged(PatientLookupDto? value)
        {
            OpenPatientCardCommand.NotifyCanExecuteChanged();
            RemovePatientCommand.NotifyCanExecuteChanged();
        }

        partial void OnSearchTextChanged(string value)
        {
            _patientsView?.Refresh();
            OnPropertyChanged(nameof(UniquePatients));
            if (IsAdmin) ScheduleGraphUpdate();
        }

        partial void OnStartDateChanged(DateTime? value)
        {
            _patientsView?.Refresh();
            OnPropertyChanged(nameof(UniquePatients));
            if (IsAdmin) ScheduleGraphUpdate();
        }

        partial void OnEndDateChanged(DateTime? value)
        {
            _patientsView?.Refresh();
            OnPropertyChanged(nameof(UniquePatients));
            if (IsAdmin) ScheduleGraphUpdate();
        }

        // ============================================================
        // КАМАНДА ДАДАВАННЯ ПАЦЫЕНТА
        // ============================================================
        [RelayCommand]
        private void OpenAddPatient()
        {
            try
            {
                // Выкарыстоўваем метад з Action, які спачатку захавае спіс пацыентаў у стэк гісторыі,
                // а затым створыць і асінхронна ініцыялізуе экран дадавання
                _navigationService.NavigateTo<AddPatientViewModel>(async (viewModel) =>
                {
                    await viewModel.InitializeAsync(
                        onSave: () => _navigationService.GoBack(),
                        onCancel: () => _navigationService.GoBack(),
                        existingPatient: null
                    );
                });
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"Памылка адкрыцця экрана: {ex.Message}", "Памылка");
            }
        }

        // ============================================================
        // ЗАГРУЗКА ДАДЗЕНЫХ
        // ============================================================
        [RelayCommand]
        private async Task LoadDataFromServerAsync()
        {
            _loadCts?.Cancel();
            _loadCts?.Dispose();
            _loadCts = new CancellationTokenSource();
            var token = _loadCts.Token;

            IsAdmin = _userSession.IsAdminOrManager;
            try
            {
                IsLoading = true;
                _allPatients.Clear();

                var serverData = await _patientService.GetPatientsLookupAsync();

                if (token.IsCancellationRequested) return;

                if (serverData != null)
                {
                    foreach (var item in serverData) _allPatients.Add(item);

                    _patientsView = CollectionViewSource.GetDefaultView(_allPatients);
                    _patientsView.Filter = FilterPatients;
                    OnPropertyChanged(nameof(UniquePatients));
                }

                if (IsAdmin && !token.IsCancellationRequested)
                {
                    StartDate = DateTime.Today.AddMonths(-1);
                    EndDate = DateTime.Today;

                    var visitsData = await _patientService.GetAdminStatsAsync();
                    if (!token.IsCancellationRequested && visitsData != null)
                    {
                        _cachedVisits = visitsData.ToList();
                        UpdateAdminGraph();
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Нармальна – запыт адменены
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                _dialogService.ShowError($"Памылка загрузкі: {ex.Message}", "Памылка");
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ============================================================
        // ІНШЫЯ КАМАНДЫ
        // ============================================================
        [RelayCommand(CanExecute = nameof(HasSelectedPatient))]
        private async Task OpenPatientCard()
        {
            if (SelectedPatient == null) return;

            _navigationService.NavigateTo<PatientCardViewModel>(async vm =>
            {
                await vm.InitializeAsync(
                    SelectedPatient.CardNumber,
                    SelectedPatient.PatientName,  // <-- ДАДАЙЦЕ ГЭТЫ АРГУМЕНТ
                    () => _navigationService.GoBack()
                );
            });
        }

        private bool HasSelectedPatient() => SelectedPatient != null;

        [RelayCommand(CanExecute = nameof(HasSelectedPatient))]
        private async Task RemovePatientAsync()
        {
            if (SelectedPatient == null) return;

            bool confirm = _dialogService.Confirm($"Выдаліць пацыента {SelectedPatient.PatientName}?", "Пацверджанне");
            if (!confirm) return;

            IsLoading = true;
            bool success = await _patientService.DeletePatientAsync(SelectedPatient.CardNumber);

            if (success)
            {
                var toRemove = _allPatients.Where(p => p.CardNumber == SelectedPatient.CardNumber).ToList();
                foreach (var p in toRemove) _allPatients.Remove(p);
                OnPropertyChanged(nameof(UniquePatients));

                if (IsAdmin)
                {
                    var visitsData = await _patientService.GetAdminStatsAsync();
                    if (visitsData != null)
                    {
                        _cachedVisits = visitsData.ToList();
                        UpdateAdminGraph();
                    }
                    else
                    {
                        _cachedVisits = new List<PatientLookupDto>();
                        GlobalStatsPlot.Clear();
                        OnPropertyChanged(nameof(GlobalStatsPlot));
                    }
                }
            }
            else
            {
                _dialogService.ShowWarning("Адмова ў выдаленні! Магчыма, у вас няма правоў.", "Памылка");
            }

            IsLoading = false;
        }

        // ============================================================
        // ФІЛЬТР, ГРАФІК, ДАПАМОЖНЫЯ МЕТАДЫ
        // ============================================================
        private bool FilterPatients(object obj)
        {
            if (string.IsNullOrWhiteSpace(SearchText)) return true;
            if (obj is not PatientLookupDto patient) return false;

            string search = SearchText.ToLower().Trim();

            bool matchesCard = (patient.CardNumber ?? "").ToLower().Contains(search);
            bool matchesName = (patient.PatientName ?? "").ToLower().Contains(search);
            bool matchesSpecies = (patient.SpeciesName ?? "").ToLower().Contains(search);

            return matchesCard || matchesName || matchesSpecies;
        }

        private void UpdateAdminGraph()
        {
            if (!IsAdmin || _cachedVisits == null || !_cachedVisits.Any())
            {
                GlobalStatsPlot.Clear();
                OnPropertyChanged(nameof(GlobalStatsPlot));
                return;
            }

            var filtered = _cachedVisits
                .Where(v => v.TestDate.HasValue &&
                            (!StartDate.HasValue || v.TestDate.Value.Date >= StartDate.Value.Date) &&
                            (!EndDate.HasValue || v.TestDate.Value.Date <= EndDate.Value.Date))
                .ToList();

            if (!filtered.Any())
            {
                GlobalStatsPlot.Clear();
                OnPropertyChanged(nameof(GlobalStatsPlot));
                return;
            }

            var stats = filtered
                .GroupBy(v => v.TestDate!.Value.Date)
                .Select(g => new {
                    Date = g.Key,
                    Count = (double)g.Select(v => v.CardNumber).Distinct().Count()
                })
                .OrderBy(s => s.Date)
                .ToList();

            GlobalStatsPlot.Clear();

            double[] xs = stats.Select(s => s.Date.ToOADate()).ToArray();
            double[] ys = stats.Select(s => s.Count).ToArray();

            var scatter = GlobalStatsPlot.Add.Scatter(xs, ys);
            scatter.Color = Colors.CornflowerBlue;
            scatter.MarkerSize = 10;
            scatter.LineWidth = 2;

            GlobalStatsPlot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(
                stats.Select(s => new ScottPlot.Tick(s.Date.ToOADate(), s.Date.ToString("dd.MM"))).ToArray()
            );

            GlobalStatsPlot.Axes.Bottom.Label.Text = "Дата візіту";
            GlobalStatsPlot.Axes.Left.Label.Text = "Колькасць унікальных пацыентаў";

            
            var yTickGen = new ScottPlot.TickGenerators.NumericAutomatic();           
            yTickGen.IntegerTicksOnly = true;            
            GlobalStatsPlot.Axes.Left.TickGenerator = yTickGen;


            GlobalStatsPlot.Axes.AutoScale();
            OnPropertyChanged(nameof(GlobalStatsPlot));
        }

        private void ScheduleGraphUpdate()
        {
            _graphCts?.Cancel();
            _graphCts = new CancellationTokenSource();
            var token = _graphCts.Token;

            Task.Delay(300, token).ContinueWith(t =>
            {
                if (!t.IsCanceled && !token.IsCancellationRequested)
                {
                    if (Application.Current != null)
                    {
                        Application.Current.Dispatcher.Invoke(() => { if (IsAdmin) UpdateAdminGraph(); });
                    }
                    else
                    {
                        if (IsAdmin) UpdateAdminGraph();
                    }
                }
            }, token, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
        }

        public void ConfigureNavigation(Action<PatientLookupDto> onPatientSelected)
        {
            _onPatientSelected = onPatientSelected;
        }


    }
}