

        using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Text.Json;
using ClientDiagnostics.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Reflection;
using System.Data;
using System.Windows;
using ClientDiagnostics.Messages;
using CommunityToolkit.Mvvm.Messaging;

namespace ClientDiagnostics.ViewModels
    {
        public partial class AdminViewModel : ObservableObject
        {
            private readonly AdminReferenceService _adminService;
            private readonly IDialogService _dialogService;
            private readonly INavigationService _navigationService;

            // Бягучы абраны даведнік (па змаўчанні — Species)
            [ObservableProperty]
            private string _selectedEntity = "Species";

            // Спіс даступных для адміністратара даведнікаў
            [ObservableProperty]
            private ObservableCollection<string> _availableEntities = new()
        {
            "Species", "Test", "Diagnosis", "State", "TestInterpretation", "TestNorm"
        };

            // Спіс элементаў, які адлюстроўваецца ў табліцы (WPF DataGrid)
            [ObservableProperty]
            private ObservableCollection<object> _items = new();

            // Элемент, які карыстальнік вылучыў у табліцы
            [ObservableProperty]
            private object? _selectedItem;

            // Індыкатар загрузкі (для ProgressBar ці Spinner)
            [ObservableProperty]
            private bool _isLoading;

            // Аб'ект, які зараз ствараецца альбо рэдагуецца ў форме
            [ObservableProperty]
            private object? _editItem;

            // Флаг рэжыму: true — рэдагаванне, false — стварэнне новага
            [ObservableProperty]
            private bool _isEditMode;

            public AdminViewModel(
                AdminReferenceService adminService,
                IDialogService dialogService,
                INavigationService navigationService)
            {
                _adminService = adminService;
                _dialogService = dialogService;
                _navigationService = navigationService;

            WeakReferenceMessenger.Default.Register<RefreshReferenceTableMessage>(this, (r, m) =>
            {
                // Калі прылятае сігнал — прымусова выклікаем загрузку табліцы ў UI-патоку
                System.Windows.Application.Current.Dispatcher.Invoke(async () => await LoadDataAsync());
            });
            // Запускаем першасную загрузку дадзеных пры адкрыцці экрана
            _ = LoadDataAsync();
            }

            // Аўтаматычны выклік пры змене даведніка ў ComboBox
            partial void OnSelectedEntityChanged(string value)
            {
                _ = LoadDataAsync();
            }

        private async Task LoadDataAsync()
        {
            try
            {
                IsLoading = true;
                SelectedItem = null;
                Items.Clear(); // Просто очищаем коллекцию, не меняя её тип

                var type = GetEntityType(SelectedEntity);
                System.Diagnostics.Debug.WriteLine($"Admin: SelectedEntity={SelectedEntity}, Type={type?.FullName ?? "null"}");

                if (type == null)
                {
                    _dialogService.ShowError($"Тип модели для справочника '{SelectedEntity}' не найден.", "Ошибка");
                    return;
                }

                // Вызываем оригинальный метод (выполняет constraint where T : class)
                var method = typeof(AdminReferenceService).GetMethod("GetAllAsync")?.MakeGenericMethod(type);
                if (method == null)
                {
                    _dialogService.ShowError("Техническая ошибка: метод GetAllAsync не найден.", "Ошибка");
                    return;
                }

                var task = (Task)method.Invoke(_adminService, new object[] { SelectedEntity })!;
                await task.ConfigureAwait(true);

                var propertyInfo = task.GetType().GetProperty("Result");
                var rawResult = propertyInfo?.GetValue(task) as System.Collections.IEnumerable;

                if (rawResult != null)
                {
                    // Получаем только простые свойства класса (исключаем навигационные коллекции)
                    var props = System.ComponentModel.TypeDescriptor.GetProperties(type)
                        .Cast<System.ComponentModel.PropertyDescriptor>()
                        .Where(p => p.PropertyType.IsPrimitive ||
                                    p.PropertyType == typeof(string) ||
                                    p.PropertyType == typeof(decimal) ||
                                    p.PropertyType == typeof(double) ||
                                    p.PropertyType == typeof(int) ||
                                    p.PropertyType == typeof(long) ||
                                    System.Nullable.GetUnderlyingType(p.PropertyType) != null)
                        .ToList();

                    foreach (var item in rawResult)
                    {
                        // Создаем динамический ExpandoObject
                        var expando = new System.Dynamic.ExpandoObject();
                        var expandoDict = (IDictionary<string, object?>)expando;

                        // Заполняем его свойствами (Id, TestName, UnitOfMeasure и т.д.) строго в PascalCase
                        foreach (var prop in props)
                        {
                            expandoDict[prop.Name] = prop.GetValue(item);
                        }

                        // Добавляем в коллекцию. WPF DataGrid при AutoGenerateColumns="True"
                        // великолепно умеет генерировать колонки по свойствам ExpandoObject,
                        // если привязать их через кастомный дескриптор в DataGrid!
                        Items.Add(expando);
                    }

                    // Уведомляем интерфейс
                    OnPropertyChanged(nameof(Items));
                    System.Diagnostics.Debug.WriteLine($"Admin: успешно загружено {Items.Count} записей.");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Admin ошибка загрузки: {ex.Message}");
                _dialogService.ShowError($"Не удалось загрузить данные: {ex.Message}", "Ошибка");
            }
            finally
            {
                IsLoading = false;
            }
        }





        [RelayCommand]
        private void AddNew()
        {
            _navigationService.NavigateTo<EditReferenceViewModel>(async vm =>
            {
                await vm.InitializeAsync(SelectedEntity, null, () => _ = LoadDataAsync());
            });
        }

       
       
        [RelayCommand]
        private void EditSelected()
        {
            if (SelectedItem is not DataRowView rowView)
            {
                _dialogService.ShowWarning("Калі ласка, абярыце запіс у табліцы для рэдагавання.", "Увага");
                return;
            }

            var row = rowView.Row;
            var type = GetEntityType(SelectedEntity);
            if (type == null)
            {
                _dialogService.ShowError($"Тып для сутнасці '{SelectedEntity}' не знойдзены.", "Памылка");
                return;
            }

            var instance = Activator.CreateInstance(type);
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (row.Table.Columns.Contains(prop.Name))
                {
                    var val = row[prop.Name];
                    if (val != DBNull.Value)
                    {
                        try
                        {
                            var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                            var safeVal = Convert.ChangeType(val, targetType);
                            prop.SetValue(instance, safeVal);
                        }
                        catch { /* ігнаруем */ }
                    }
                }
            }

            _navigationService.NavigateTo<EditReferenceViewModel>(async vm =>
            {
                await vm.InitializeAsync(SelectedEntity, instance, () => _ = LoadDataAsync());
            });
        }
        // 3. Выдаленне запісу па ID
        [RelayCommand]
        private async Task DeleteSelectedAsync()
        {
            long id = 0;

            // Спрабуем дастаць ID як з DataRowView, так і з ExpandoObject (слоўніка)
            if (SelectedItem is System.Data.DataRowView rowView)
            {
                if (!rowView.Row.Table.Columns.Contains("Id"))
                {
                    _dialogService.ShowError("Памылка: у гэтай табліцы няма калонкі Id.", "Памылка");
                    return;
                }
                id = Convert.ToInt64(rowView.Row["Id"]); // ці з expandoDict
               

            }
            else if (SelectedItem is System.Collections.Generic.IDictionary<string, object?> expandoDict)
            {
                if (!expandoDict.ContainsKey("Id") || expandoDict["Id"] == null)
                {
                    _dialogService.ShowError("Памылка: у гэтым запісе няма калонкі Id.", "Памылка");
                    return;
                }
                id = Convert.ToInt64(expandoDict["Id"]);
            }
            else
            {
                _dialogService.ShowWarning("Калі ласка, абярыце запіс у табліцы для выдалення.", "Увага");
                return;
            }

            // Пацверджанне выдалення
            var confirm = _dialogService.Confirm($"Вы сапраўды хочаце выдаліць гэты запіс з даведніка '{SelectedEntity}'?", "Пацверджанне");
            if (!confirm) return;

            try
            {
                IsLoading = true;
                await _adminService.DeleteAsync(SelectedEntity, id);

                _dialogService.ShowWarning("Запіс паспяхова выдалены.", "Выканана");
            }
            catch (Exception ex)
            {
                var realError = ex.InnerException?.Message ?? ex.Message;
                _dialogService.ShowError($"Нельга выдаліць запіс: {ex.Message}", "Памылка выдалення");
            }
            finally
            {
                // Гэты код выканаецца ў любым выпадку і абновіць экран!
                await LoadDataAsync();
                IsLoading = false;
            }

        }


        // 4. Захаванне (Стварэнне альбо Абнаўленне)
        [RelayCommand]
        private async Task SaveEditAsync()
        {
            if (EditItem == null) return;

            try
            {
                IsLoading = true;
                if (IsEditMode)
                {
                    // Адпраўляем PUT запыт на сервер з аб'ектам мадэлі
                    await _adminService.UpdateAsync(SelectedEntity, EditItem);
                    _dialogService.ShowWarning("Змены паспяхова захаваны ў базе дадзеных.", "Абноўлена");
                }
                else
                {
                    // Адпраўляем POST запыт на сервер з новым аб'ектам мадэлі
                    await _adminService.CreateAsync(SelectedEntity, EditItem);
                    _dialogService.ShowWarning("Новы запіс паспяхова дададзены.", "Створана");
                }

                // Абнаўляем табліцу на экране і зачыняем форму рэдагавання
                await LoadDataAsync();
                EditItem = null;
                IsEditMode = false;
            }
            catch (Exception ex)
            {
                _dialogService.ShowError($"Памылка пры захаванні: {ex.Message}", "Памылка сервера");
            }
            finally
            {
                IsLoading = false;
            }
        }

        // 5. Скасаванне рэдагавання / стварэння
        [RelayCommand]
        private void CancelEdit() // Вернули void!
        {
            EditItem = null;
            IsEditMode = false;

            // Прымусова вяртаем назву, калі яна скінулася
            if (string.IsNullOrEmpty(SelectedEntity))
            {
                SelectedEntity = "Species";
            }

            // Выкарыстоўваем Dispatcher, каб UI-паток WPF гарантавана абнавіў DataGrid на экране
            System.Windows.Application.Current.Dispatcher.Invoke(async () =>
            {
                await LoadDataAsync();
            });
        }



        // 6. Назад на папярэдні экран праграмы
        [RelayCommand]
        private void GoBack()
        {
            _navigationService.GoBack();
        }


        // =========================================================================
        // ДАПАМОЖНЫЯ МЕТАДЫ
        // =========================================================================
        private Type? GetEntityType(string entityName)
            {
                // ВЫПРАЎЛЕНА: Больш надзейны пошук тыпу па ўсіх загружаных зборках праекта.
                // Гэта цалкам вырашае праблему Lazy Loading зборак у WPF.
                var fullName = $"Diagnostics.Shared.Models.{entityName}"; 
                return AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(fullName)).FirstOrDefault(t => t != null);
            }
        }
    }
