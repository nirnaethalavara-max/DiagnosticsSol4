using ClientDiagnostics.Infrastructure;
using ClientDiagnostics.Services;
using ClientDiagnostics.ViewModels;
using Moq;
using Refit;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;
using FluentAssertions;

namespace ClientDiagnostics.Tests.ViewModels
{
    public class AdminViewModelTests
    {
        private readonly Mock<IAdminReferenceApi> _adminApiMock;
        private readonly AdminReferenceService _adminService;
        private readonly Mock<IDialogService> _dialogServiceMock;
        private readonly Mock<INavigationService> _navServiceMock;
        private readonly AdminViewModel _viewModel;

        public AdminViewModelTests()
        {
            _adminApiMock = new Mock<IAdminReferenceApi>();
            _adminService = new AdminReferenceService(_adminApiMock.Object);
            _dialogServiceMock = new Mock<IDialogService>();
            _navServiceMock = new Mock<INavigationService>();

            _viewModel = new AdminViewModel(
                _adminService,
                _dialogServiceMock.Object,
                _navServiceMock.Object);
        }

        [Fact]
        public void GoBackCommand_ShouldNavigateBack()
        {
            // Act
            _viewModel.GoBackCommand.Execute(null);

            // Assert
            _navServiceMock.Verify(x => x.GoBack(), Times.Once);
        }

       
        [Fact]
        public void AddNewCommand_ShouldNavigateToEditReferenceViewModel()
        {
            // Act
            _viewModel.AddNewCommand.Execute(null);

            // Assert
            // Проверяем, что метод AddNew действительно вызвал навигацию к экрану редактирования справочников
            _navServiceMock.Verify(x => x.NavigateTo<EditReferenceViewModel>(It.IsAny<Action<EditReferenceViewModel>>()), Times.Once);
        }


        [Fact]
        public void EditSelectedCommand_ShouldNavigateToEditReferenceViewModel()
        {
            // Arrange
            // 1. Принудительно загружаем тип в домен, чтобы рефлексия не упала
            var forceLoadType = typeof(Diagnostics.Shared.Models.Species);
            _viewModel.SelectedEntity = "Species";

            // 2. Создаем реальную DataTable и строку DataRowView для обхода любых проверок типа
            var table = new System.Data.DataTable();
            table.Columns.Add("Id", typeof(long));
            table.Columns.Add("Name", typeof(string));

            var row = table.NewRow();
            row["Id"] = 1L;
            row["Name"] = "Dog";
            table.Rows.Add(row);

            // Берем первое представление строки (это и есть тип DataRowView)
            _viewModel.SelectedItem = table.DefaultView[0];

            // Act
            _viewModel.EditSelectedCommand.Execute(null);

            // Assert
            // Теперь код пройдёт любую проверку типа (и DataTable, и рефлексию) и вызовет навигацию!
            _navServiceMock.Verify(x => x.NavigateTo<EditReferenceViewModel>(It.IsAny<Action<EditReferenceViewModel>>()), Times.Once);
        }




        [Fact]
        public async Task DeleteSelectedAsync_WithoutConfirmation_ShouldNotCallApi()
        {
            // Arrange
            var item = new object();
            _viewModel.SelectedItem = item;
            _dialogServiceMock.Setup(x => x.Confirm(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

            // Act
            await _viewModel.DeleteSelectedCommand.ExecuteAsync(null);

            // Assert
            // Заменили It.IsAny<object>() на It.IsAny<string>()
            _adminApiMock.Verify(x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);

        }
    }
}