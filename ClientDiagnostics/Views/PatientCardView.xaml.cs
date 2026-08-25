using System.Windows;
using System.Windows.Controls;
using ClientDiagnostics.ViewModels;

namespace ClientDiagnostics.Views
{
    public partial class PatientCardView : UserControl
    {
        public PatientCardView()
        {
            InitializeComponent();
        }

        private void WpfPlotCtrl_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is PatientCardViewModel viewModel)
            {
                WpfPlotCtrl.Reset(viewModel.MyPlotModel);
                WpfPlotCtrl.Refresh();

                viewModel.PropertyChanged += (s, args) =>
                {
                    if (args.PropertyName == nameof(PatientCardViewModel.MyPlotModel))
                    {
                        WpfPlotCtrl.Refresh();
                    }
                };
            }
        }
    }
}