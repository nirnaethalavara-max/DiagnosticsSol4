using System.Windows;
using System.Windows.Controls;
using ClientDiagnostics.ViewModels;

namespace ClientDiagnostics.Views
{
    public partial class PatientsListView : UserControl
    {
        public PatientsListView()
        {
            InitializeComponent();
        }

        private void WpfPlotCtrl_Loaded(object sender, RoutedEventArgs e)
        {
            // Атрымліваем доступ да нашай ViewModel, якая прывязана да гэтай старонкі
            if (DataContext is PatientsListViewModel viewModel)
            {
                // Закідваем спасылку на рэальны плот з ViewModel у UI кантрол!
                // Цяпер распрацаваны намі `GlobalStatsPlot` звязаны з гэтым акном
                WpfPlotCtrl.Reset(viewModel.GlobalStatsPlot);
                WpfPlotCtrl.Refresh();

                // Падпісваемся на змены: калі ў ViewModel выклікаецца OnPropertyChanged, графік перамалюецца
                viewModel.PropertyChanged += (s, args) =>
                {
                    if (args.PropertyName == nameof(PatientsListViewModel.GlobalStatsPlot))
                    {
                        // Гэты радок прымусова скажа ScottPlot перамаляваць асяроддзе на экране
                        WpfPlotCtrl.Refresh();
                    }
                };
            }
        }

        private async void PatientsListView_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is PatientsListViewModel viewModel)
            {
                // Выклікаем каманду загрузкі наўпрост
                await viewModel.LoadDataFromServerCommand.ExecuteAsync(null);
            }
        }
    }
}
