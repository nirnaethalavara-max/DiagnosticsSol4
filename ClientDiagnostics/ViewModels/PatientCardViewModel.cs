using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Diagnostics.Shared.AuthDto;
using Refit;
using ScottPlot;

namespace ClientDiagnostics.ViewModels
{
    public partial class PatientCardViewModel : ObservableObject
    {
        private readonly IPatientsApi _patientsApi;
        private readonly IDiagnosticApi _diagnosticApi;
        private readonly IDialogService _dialogService;
        private readonly INavigationService _navigationService;

        private string? _cardNumber;
        private Action? _onBack;

        public PatientCardViewModel(
            IPatientsApi patientsApi,
            IDiagnosticApi diagnosticApi,
            IDialogService dialogService,
            INavigationService navigationService)
        {
            _patientsApi = patientsApi;
            _diagnosticApi = diagnosticApi;
            _dialogService = dialogService;
            _navigationService = navigationService;
        }

        // Імя пацыента перадаецца знешне
        [ObservableProperty]
        private string _patientName = string.Empty;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private ObservableCollection<TestResultItemViewModel> _testHistory = new();

        [ObservableProperty]
        private TestResultItemViewModel? _selectedTest;

        public Plot MyPlotModel { get; } = new();

        public async Task InitializeAsync(string cardNumber, string patientName, Action onBack)
        {
            _cardNumber = cardNumber;
            PatientName = patientName;
            _onBack = onBack;
            await LoadPatientHistoryAsync();
        }

        private async Task LoadPatientHistoryAsync()
        {
            if (string.IsNullOrEmpty(_cardNumber)) return;

            try
            {
                IsLoading = true;
                TestHistory.Clear();

                var history = await _patientsApi.GetPatientHistoryAsync(_cardNumber);
                if (history != null && history.Any())
                {
                    foreach (var item in history)
                        TestHistory.Add(new TestResultItemViewModel { Test = item });
                }
            }
            catch (ApiException ex)
            {
                _dialogService.ShowError($"Памылка загрузкі гісторыі: {ex.Message}", "Памылка");
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"Памылка: {ex.Message}", "Памылка");
            }
            finally
            {
                IsLoading = false;
            }
        }

        partial void OnSelectedTestChanged(TestResultItemViewModel? value)
        {
            if (value == null)
            {
                MyPlotModel.Clear();
                OnPropertyChanged(nameof(MyPlotModel));
                return;
            }

            UpdateChart(value.Test.TestId, value.Test.TestName);
        }

        private void UpdateChart(long testId, string testName)
        {
            var history = TestHistory
                .Where(t => t.Test.TestId == testId)
                .OrderBy(t => t.Test.TestDate)
                .Select(t => t.Test)
                .ToList();

            if (history.Count == 0) return;

            MyPlotModel.Clear();

            double[] xs = Enumerable.Range(0, history.Count).Select(i => (double)i).ToArray();
            double[] ys = history.Select(h => h.ResultValue).ToArray();

            var scatter = MyPlotModel.Add.Scatter(xs, ys);
            scatter.Color = Colors.CornflowerBlue;
            scatter.LineWidth = 2;
            scatter.MarkerSize = 8;

            var ticks = history
                .Select((h, i) => new ScottPlot.Tick(i, DateTime.TryParse(h.TestDate, out var dt) ? dt.ToString("dd.MM") : "?"))
                .ToArray();

            MyPlotModel.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(ticks);
            MyPlotModel.Title(testName);
            MyPlotModel.Axes.AutoScale();

            OnPropertyChanged(nameof(MyPlotModel));
        }

        [RelayCommand]
        private void GoBack()
        {
            _onBack?.Invoke();
        }

        [RelayCommand]
        private async Task DeleteSelectedTestAsync()
        {
            if (SelectedTest == null) return;

            bool confirm = _dialogService.Confirm($"Выдаліць аналіз '{SelectedTest.Test.TestName}'?", "Пацверджанне");
            if (!confirm) return;

            try
            {
                IsLoading = true;
                await _patientsApi.DeleteSingleRecordAsync(SelectedTest.Test.Id);
                TestHistory.Remove(SelectedTest);
                SelectedTest = null;

                if (TestHistory.Count == 0)
                {
                    MyPlotModel.Clear();
                    OnPropertyChanged(nameof(MyPlotModel));
                }
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"Памылка: {ex.Message}", "Памылка");
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ============================================================
        // ДЫЯГНОСТЫКА
        // ============================================================
        [RelayCommand]
        private async Task RunAutoDiagnosticsAsync()
        {
            await RunDiagnosticsAsync(null);
        }

        [RelayCommand]
        private async Task RunSelectedDiagnosticsAsync()
        {
            var selectedIds = TestHistory.Where(t => t.IsSelected).Select(t => t.Test.Id).ToList();
            if (!selectedIds.Any())
            {
                _dialogService.ShowWarning("Абярыце хаця б адзін тэст для дыягностыкі.", "Папярэджанне");
                return;
            }
            await RunDiagnosticsAsync(selectedIds);
        }

        private async Task RunDiagnosticsAsync(List<long>? selectedIds)
        {
            if (string.IsNullOrEmpty(_cardNumber)) return;

            try
            {
                IsLoading = true;
                var request = new DiagnosticRequestDto
                {
                    CardNumber = _cardNumber,
                    SelectedRecordIds = selectedIds ?? new List<long>()
                };

                var diagnoses = await _diagnosticApi.AnalyzeAsync(request);
                if (diagnoses == null || !diagnoses.Any())
                {
                    _dialogService.ShowWarning("Дыягназаў не знойдзена.", "Вынік");
                }
                else
                {
                    var message = string.Join("\n", diagnoses.Select(d => $"- {d.Name}"));
                    _dialogService.ShowWarning($"Знойдзеныя дыягназы:\n{message}", "Вынік дыягностыкі");
                }
            }
            catch (ApiException ex)
            {
                _dialogService.ShowError($"Памылка API: {ex.Message}", "Памылка");
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"Памылка дыягностыкі: {ex.Message}", "Памылка");
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private async Task EditPatientAsync()
        {
            if (string.IsNullOrEmpty(_cardNumber)) return;

            try
            {
                IsLoading = true;
                var fullData = await _patientsApi.GetPatientFullAsync(_cardNumber);

                // Праверка: ці прыйшлі даныя
                System.Diagnostics.Debug.WriteLine($"[DEBUG] fullData: CardNumber={fullData?.CardNumber}, SpeciesId={fullData?.SpeciesId}, Gender={fullData?.Gender}");

                _navigationService.NavigateTo<AddPatientViewModel>((vm) =>
                {
                    _ = vm.InitializeWithFullDataAsync(
                        onSave: () =>
                        {
                            _navigationService.GoBack();
                            PatientName = vm.PatientName;
                            _ = LoadPatientHistoryAsync();
                        },
                        onCancel: () => _navigationService.GoBack(),
                        patientData: fullData
                    );
                });
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"Памылка: {ex.Message}", "Памылка");
            }
            finally
            {
                IsLoading = false;
            }
        }
    }

    // ============================================================
    // АБГОРТКА ДЛЯ ТЭСТА З ГАЛАЧКОЙ
    // ============================================================
    public partial class TestResultItemViewModel : ObservableObject
    {
        public TestResultDto Test { get; set; } = null!;

        [ObservableProperty]
        private bool _isSelected;
    }


}