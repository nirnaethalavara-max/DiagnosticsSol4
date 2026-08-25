using System.Windows.Controls;
using System.Collections.Generic;
using ClientDiagnostics.ViewModels;

namespace ClientDiagnostics.Views
{
    public partial class AdminView : UserControl
    {
        public AdminView()
        {
            InitializeComponent();

            DataContextChanged += (s, e) =>
            {
                if (DataContext is AdminViewModel vm)
                {
                    vm.PropertyChanged += (sender, args) =>
                    {
                        if (args.PropertyName == nameof(AdminViewModel.Items))
                        {
                            if (vm.Items == null || vm.Items.Count == 0)
                            {
                                GridData.ItemsSource = null;
                                return;
                            }

                            // ГЕНИАЛЬНЫЙ ТРЮК: Строим системную DataTable по ключам динамического объекта.
                            // DataTable — это родной тип для DataGrid, он мгновенно строит нужные колонки с текстом!
                            var dataTable = new System.Data.DataTable();

                            // Берем первый элемент, чтобы узнать структуру колонок
                            var firstItem = vm.Items[0] as IDictionary<string, object>;
                            if (firstItem != null)
                            {
                                foreach (var key in firstItem.Keys)
                                {
                                    dataTable.Columns.Add(key);
                                }

                                // Заполняем строки данными
                                foreach (var item in vm.Items)
                                {
                                    var dict = item as IDictionary<string, object>;
                                    if (dict != null)
                                    {
                                        var row = dataTable.NewRow();
                                        foreach (var key in dict.Keys)
                                        {
                                            row[key] = dict[key] ?? System.DBNull.Value;
                                        }
                                        dataTable.Rows.Add(row);
                                    }
                                }
                            }

                            // Привязываем готовую DataTable. Шапка и данные появятся на 100%!
                            GridData.ItemsSource = dataTable.DefaultView;
                        }
                    };
                }
            };


        }
        private void GridData_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var grid = sender as DataGrid;
            var vm = DataContext as AdminViewModel;
            if (vm != null && grid?.SelectedItem != null)
            {
                vm.SelectedItem = grid.SelectedItem;
                System.Diagnostics.Debug.WriteLine($"Выбраны: {grid.SelectedItem.GetType()}");
            }
        }
    }
}
