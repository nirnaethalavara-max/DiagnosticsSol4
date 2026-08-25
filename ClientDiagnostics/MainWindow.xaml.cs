using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ClientDiagnostics.ViewModels;

namespace ClientDiagnostics
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // DI-кантэйнер сам збярэ MainViewModel і перадасць яе сюды
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();

            // Звязваем інтэрфейс (XAML) з логікай (ViewModel)
            DataContext = viewModel;
        }
    }
}