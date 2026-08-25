using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Diagnostics.Shared.AuthDto;
using Refit;

namespace ClientDiagnostics.ViewModels
{
    public partial class AddPatientViewModel : ObservableObject
    {
        private readonly IPatientsApi _patientsApi;
        private readonly IDictionaryApi _dictionaryApi;
        private readonly IDialogService _dialogService;

        // ============================================================
        // КАЛБЭКІ
        // ============================================================
        private Action? _onSave;
        private Action? _onCancel;
        private PatientLookupDto? _existingPatient;

        // ============================================================
        // КАНСТРУКТАР
        // ============================================================
        public AddPatientViewModel(
            IPatientsApi patientsApi,
            IDictionaryApi dictionaryApi,
            IDialogService dialogService)
        {
            _patientsApi = patientsApi;
            _dictionaryApi = dictionaryApi;
            _dialogService = dialogService;

            // Загружаем слоўнікі (спіс відаў і тэстаў)
            _ = LoadDictionaryDataAsync();

            // Дадаём адзін пусты тэст для новага пацыента
            SelectedTests.Add(new TestEntry());

        }

        // ============================================================
        // ІНІЦЫЯЛІЗАЦЫЯ
        // ============================================================
        public async Task InitializeAsync(Action onSave, Action onCancel, PatientLookupDto? existingPatient = null)
        {
            _onSave = onSave;
            _onCancel = onCancel;
            _existingPatient = existingPatient;

            // Чакаем, пакуль загрузяцца слоўнікі
            if (AllAvailableTests.Count == 0)
            {
                await LoadDictionaryDataAsync();
            }

            // Калі ёсць існуючы пацыент, усталёўваем рэжым рэдагавання
            if (_existingPatient != null)
            {
                IsEditMode = true;
                CardNumber = _existingPatient.CardNumber;
                PatientName = _existingPatient.PatientName;
                await LoadPatientHistoryAsync(_existingPatient.CardNumber);
            }
            else
            {
                IsEditMode = false;
                CardNumber = await GenerateNextCardNumberAsync();
                CardWarning = $"💡 Прысвоены новы нумар: {CardNumber}";
            }
        }

        // ============================================================
        // УЛАСЦІВАСЦІ
        // ============================================================
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        private string _cardNumber = string.Empty;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        private string _patientName = string.Empty;

        [ObservableProperty]
        private long _age;

        [ObservableProperty]
        private string _gender = string.Empty;

        [ObservableProperty]
        private string _anamnesis = string.Empty;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        private SpeciesDto? _selectedSpecies;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string _cardWarning = string.Empty;

        [ObservableProperty]
        private bool _isEditMode;

        public ObservableCollection<SpeciesDto> AllSpecies { get; } = new();
        public ObservableCollection<TestDto> AllAvailableTests { get; } = new();
        // БУДЗЕ СТАЦЬ ТАК:
        public ObservableCollection<TestEntry> SelectedTests { get; } = new();



        // ============================================================
        // АЎТАМАТЫЧНАЯ ВАЛІДАЦЫЯ НУМАРА КАРТКІ ПРЫ ЎВОДЗЕ
        // ============================================================
        partial void OnCardNumberChanged(string value)
        {
            if (IsEditMode)
            {
                CardWarning = string.Empty;
                return;
            }

            _ = CheckCardNumberUniqueAsync(value);
        }

        private async Task CheckCardNumberUniqueAsync(string number)
        {
            if (string.IsNullOrWhiteSpace(number))
            {
                CardWarning = "❌ Нумар карткі не можа быць пустым";
                return;
            }

            try
            {
                bool isExists = await _patientsApi.CheckCardNumberExistsAsync(number);

                if (isExists)
                {
                    CardWarning = "⚠️ Гэты нумар карткі ўжо выкарыстоўваецца!";
                }
                else
                {
                    CardWarning = "✅ Нумар вольны для рэгістрацыі";
                }
            }
            catch
            {
                CardWarning = "⚠️ Не ўдалося праверыць унікальнасць нумара";
            }
        }

        // ============================================================
        // ЗАГРУЗКА СЛОЎНІКАЎ
        // ============================================================
        private async Task LoadDictionaryDataAsync()
        {
            try
            {
                IsLoading = true;

                var species = await _dictionaryApi.GetSpeciesAsync();
                AllSpecies.Clear();
                foreach (var s in species) AllSpecies.Add(s);

                var tests = await _dictionaryApi.GetAvailableTestsAsync();
                AllAvailableTests.Clear();
                foreach (var t in tests) AllAvailableTests.Add(t);
            }
            catch (ApiException ex)
            {
                try
                {
                    var errorContent = await ex.GetContentAsAsync<Dictionary<string, string>>();
                    var errorMessage = errorContent?.GetValueOrDefault("message") ?? ex.Message;
                    _dialogService.ShowError($"Памылка API ({ex.StatusCode}): {errorMessage}", "Памылка загрузкі");
                }
                catch
                {
                    _dialogService.ShowError($"Памылка API: {ex.Message}", "Памылка загрузкі");
                }
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"Памылка загрузкі даных: {ex.Message}", "Памылка");
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ============================================================
        // ЗАГРУЗКА ГІСТОРЫІ ПАЦЫЕНТА
        // ============================================================
        private async Task LoadPatientHistoryAsync(string cardNumber)
        {
            try
            {
                IsLoading = true;

                if (_existingPatient != null)
                {
                    PatientName = _existingPatient.PatientName;
                    CardNumber = _existingPatient.CardNumber;
                    SelectedSpecies = AllSpecies.FirstOrDefault(s => s.Name == _existingPatient.SpeciesName);
                }

                var history = await _patientsApi.GetPatientHistoryAsync(cardNumber);

                SelectedTests.Clear();
                foreach (var item in history)
                {
                    // Шукаем поўны аб'ект тэсту ў слоўніку па Id, які прыйшоў з сервера
                    var testObj = AllAvailableTests.FirstOrDefault(t => t.Id == item.TestId);

                    var entry = new TestEntry
                    {
                        SelectedTest = testObj,
                        ResultValueString = item.ResultValue.ToString() // Наладжваем вывад лічбы ў тэкст для XAML
                    };
                    SelectedTests.Add(entry);
                }

                if (SelectedTests.Count == 0)
                {
                    SelectedTests.Add(new TestEntry());
                }
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"Памылка загрузкі гісторыі: {ex.Message}", "Памылка");
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ============================================================
        // ГЕНЕРАЦЫЯ НУМАРА КАРТКІ
        // ============================================================
        private async Task<string> GenerateNextCardNumberAsync()
        {
            try
            {
                var patients = await _patientsApi.GetPatientsLookupAsync();
                if (patients == null || !patients.Any()) return "1";

                var maxNumber = patients
                    .Select(p => int.TryParse(p.CardNumber, out int val) ? val : 0)
                    .Max();

                return (maxNumber + 1).ToString();
            }
            catch
            {
                return "1";
            }
        }

        // ============================================================
        // ЗАХАВАННЕ
        // ============================================================
        private bool CanSave()
        {
            if (IsEditMode) return true;
            return SelectedSpecies != null &&
                   !string.IsNullOrWhiteSpace(CardNumber) &&
                   !string.IsNullOrWhiteSpace(PatientName);
        }

        [RelayCommand(CanExecute = nameof(CanSave))]
        private async Task SaveAsync()
        {
            try
            {
                IsLoading = true;

                // Бяспечна мапім дадзеныя з XAML (TestEntry) у фармат, які чакае ваш сервер (TestItemDto)
                var testResults = SelectedTests
                    .Where(t => t.SelectedTest != null && !string.IsNullOrWhiteSpace(t.ResultValueString))
                    .Select(t => new TestItemDto
                    {
                        TestId = t.SelectedTest!.Id,
                        ResultValue = double.TryParse(t.ResultValueString, out var parsedValue) ? parsedValue : 0
                    })
                    .ToList();

                if (!testResults.Any())
                {
                    _dialogService.ShowWarning("Дадайце хаця б адзін тэст з вынікам!", "Папярэджанне");
                    return;
                }

                if (IsEditMode)
                {
                    // РЭДАГАВАННЕ
                    var updateDto = new PatientUpdateDto
                    {
                        PatientName = PatientName,
                        SpeciesId = SelectedSpecies!.Id,
                        Age = Age,
                        Gender = Gender,
                        Anamnesis = Anamnesis,
                        SelectedTests = testResults
                    };
                    await _patientsApi.UpdatePatientAsync(CardNumber, updateDto);
                    _dialogService.ShowWarning("Дадзеныя пацыента абноўлены!", "Поспех");
                }
                else
                {
                    // СТВАРЭННЕ
                    var createDto = new CreatePatientWithTestsDto
                    {
                        CardNumber = CardNumber,
                        PatientName = PatientName,
                        SpeciesId = SelectedSpecies!.Id,
                        Age = Age,
                        Gender = Gender,
                        Anamnesis = Anamnesis,
                        SelectedTests = testResults
                    };
                    await _patientsApi.CreatePatientAsync(createDto);
                    _dialogService.ShowWarning("Картка пацыента створана!", "Поспех");
                }
                _onSave?.Invoke();
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"Памылка захавання: {ex.Message}", "Памылка");
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ============================================================
        // ІНІЦЫЯЛІЗАЦЫЯ З ПОЎНЫМІ ДАДЗЕНЫМІ
        // ============================================================
        public async Task InitializeWithFullDataAsync(Action onSave, Action onCancel, PatientFullDto? patientData = null)
        {
            _onSave = onSave;
            _onCancel = onCancel;

            if (AllSpecies.Count == 0 || AllAvailableTests.Count == 0)
            {
                await LoadDictionaryDataAsync();
            }

            if (patientData != null)
            {
                IsEditMode = true;
                CardNumber = patientData.CardNumber;
                PatientName = patientData.PatientName;
                Age = patientData.Age ?? 0;
                Gender = patientData.Gender ?? string.Empty;
                Anamnesis = patientData.Anamnesis ?? string.Empty;

                SelectedSpecies = AllSpecies.FirstOrDefault(s => s.Id == patientData.SpeciesId);

                System.Diagnostics.Debug.WriteLine($"[DEBUG] SpeciesId={patientData.SpeciesId}, SelectedSpecies={SelectedSpecies?.Id}");

                await LoadPatientHistoryAsync(patientData.CardNumber);
            }
            else
            {
                IsEditMode = false;
                CardNumber = await GenerateNextCardNumberAsync();
                CardWarning = $"💡 Прысвоены новы нумар: {CardNumber}";
            }
        }

        // ============================================================
        // КІРАВАННЕ СПІСАМ ТЭСТАЎ
        // ============================================================
        [RelayCommand]
        private void AddTest()
        {
            SelectedTests.Add(new TestEntry());
        }

        [RelayCommand]
        private void RemoveTest(TestEntry entry)
        {
            if (entry != null && SelectedTests.Contains(entry))
            {
                SelectedTests.Remove(entry);
            }
        }
    }
}
