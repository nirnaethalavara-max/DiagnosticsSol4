using CommunityToolkit.Mvvm.ComponentModel;
using Diagnostics.Shared.AuthDto;

namespace ClientDiagnostics.ViewModels
{
    public partial class TestEntry : ObservableObject
    {
        [ObservableProperty]
        private TestDto? _selectedTest;

        [ObservableProperty]
        private string _resultValueString = string.Empty;

        // Гэта поле шукае калонка "Статус" у XAML
        public bool IsValid => SelectedTest != null && !string.IsNullOrWhiteSpace(ResultValueString);
    }
}
