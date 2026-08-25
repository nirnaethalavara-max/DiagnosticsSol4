using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ClientDiagnostics.Messages;
using ClientDiagnostics.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

namespace ClientDiagnostics.ViewModels
{
    public partial class EditReferenceViewModel : ObservableObject
    {
        private readonly AdminReferenceService _adminService;
        private readonly IDialogService _dialogService;
        private readonly INavigationService _navigationService;

        [ObservableProperty]
        private string _entityName = string.Empty;

        [ObservableProperty]
        private bool _isEditMode;

        [ObservableProperty]
        private object? _editItem;

        [ObservableProperty]
        private ObservableCollection<PropertyViewModel> _editItemProperties = new();

        [ObservableProperty]
        private bool _isLoading;

        private Action? _onSave;

        public EditReferenceViewModel(
            AdminReferenceService adminService,
            IDialogService dialogService,
            INavigationService navigationService)
        {
            _adminService = adminService;
            _dialogService = dialogService;
            _navigationService = navigationService;
        }

        public async Task InitializeAsync(string entityName, object? existingItem = null, Action? onSave = null)
        {
            EntityName = entityName;
            _onSave = onSave;

            var type = GetEntityType(entityName);
            if (type == null)
            {
                _dialogService.ShowError($"Тып для сутнасці '{entityName}' не знойдзены.", "Памылка");
                _navigationService.GoBack(); // без await
                return;
            }

            if (existingItem != null)
            {
                EditItem = existingItem;
                IsEditMode = true;
            }
            else
            {
                EditItem = Activator.CreateInstance(type);
                IsEditMode = false;
            }

            UpdateProperties();
        }

        private void UpdateProperties()
        {
            EditItemProperties.Clear();
            if (EditItem == null) return;

            var type = EditItem.GetType();
            var props = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite &&
                            (p.PropertyType.IsPrimitive ||
                             p.PropertyType == typeof(string) ||
                             p.PropertyType == typeof(decimal) ||
                             p.PropertyType == typeof(double) ||
                             p.PropertyType == typeof(int) ||
                             p.PropertyType == typeof(long) ||
                             p.PropertyType.IsEnum ||
                             Nullable.GetUnderlyingType(p.PropertyType) != null));

            foreach (var prop in props)
            {
                var currentValue = prop.GetValue(EditItem);
                EditItemProperties.Add(new PropertyViewModel
                {
                    DisplayName = prop.Name,
                    Value = currentValue?.ToString() ?? string.Empty,
                    PropertyInfo = prop,
                    Owner = EditItem
                });
            }
        }

        private Type? GetEntityType(string entityName)
        {
            var fullName = $"Diagnostics.Shared.Models.{entityName}";
            return AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType(fullName))
                .FirstOrDefault(t => t != null);
        }

        [RelayCommand]
        private async Task SaveAsync()
        {
            if (EditItem == null) return;

            try
            {
                IsLoading = true;
                if (IsEditMode)
                {
                    await _adminService.UpdateAsync(EntityName, EditItem);
                }
                else
                {
                    await _adminService.CreateAsync(EntityName, EditItem);
                }

                
_dialogService.ShowWarning("Запіс паспяхова захаваны.", "Поспех");

                // Адпраўляем сігнал абнаўлення і пры захаванні таксама:
                WeakReferenceMessenger.Default.Send(new RefreshReferenceTableMessage(EntityName));

                
                _navigationService.GoBack();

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

        [RelayCommand]
        private void Cancel()
        {
            // Адпраўляем сігнал папярэдняму экрану: "Мы зачыніліся, абнаві табліцу для сутнасці EntityName"
            WeakReferenceMessenger.Default.Send(new RefreshReferenceTableMessage(EntityName));

            _navigationService.GoBack();
        }


        // Частковы метад, які будзе выклікацца пры змене EditItem (генеруецца аўтаматычна)
        partial void OnEditItemChanged(object? value)
        {
            UpdateProperties();
        }
    }

    public partial class PropertyViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _displayName = string.Empty;

        [ObservableProperty]
        private string _value = string.Empty;

        public PropertyInfo PropertyInfo { get; set; } = null!;
        public object Owner { get; set; } = null!;

        // Частковы метад, які будзе выклікацца пры змене Value
        partial void OnValueChanged(string newValue)
        {
            if (PropertyInfo == null || Owner == null) return;
            try
            {
                object converted = Convert.ChangeType(newValue, PropertyInfo.PropertyType);
                PropertyInfo.SetValue(Owner, converted);
            }
            catch { /* ігнаруем памылкі канвертацыі */ }
        }


    }

}