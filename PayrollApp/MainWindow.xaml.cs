using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PayrollApp.Data;
using PayrollApp.Models;

namespace PayrollApp
{
    public partial class MainWindow : Window
    {
        private readonly PayrollRepository repository = new PayrollRepository();
        private bool isLoadingPeriods;

        public MainWindow()
        {
            InitializeComponent();
            SetDefaultPeriodDates();
            LoadPeriods(null);
        }

        private void SetDefaultPeriodDates()
        {
            DateTime today = DateTime.Today;
            DateTime start = new DateTime(today.Year, today.Month, 1);
            PeriodStartPicker.SelectedDate = start;
            PeriodEndPicker.SelectedDate = start.AddMonths(1).AddDays(-1);
        }

        private void LoadPeriods(int? periodToSelect)
        {
            try
            {
                isLoadingPeriods = true;
                List<PayrollPeriod> periods = repository.GetPayrollPeriods();
                PeriodComboBox.ItemsSource = periods;

                DateTime? startDate = PeriodStartPicker.SelectedDate;
                DateTime? endDate = PeriodEndPicker.SelectedDate;
                bool selectedDatesAlreadyExist = startDate.HasValue
                    && endDate.HasValue
                    && periods.Exists(period =>
                        period.PeriodStart.Date == startDate.Value.Date
                        && period.PeriodEnd.Date == endDate.Value.Date);

                if (selectedDatesAlreadyExist && periods.Count > 0)
                {
                    DateTime nextStart = new DateTime(
                        periods[0].PeriodStart.Year,
                        periods[0].PeriodStart.Month,
                        1).AddMonths(1);
                    PeriodStartPicker.SelectedDate = nextStart;
                    PeriodEndPicker.SelectedDate = nextStart.AddMonths(1).AddDays(-1);
                }

                if (periodToSelect.HasValue)
                    PeriodComboBox.SelectedValue = periodToSelect.Value;

                if (PeriodComboBox.SelectedIndex < 0 && periods.Count > 0)
                    PeriodComboBox.SelectedIndex = 0;

                isLoadingPeriods = false;
                LoadPayrollEntries();
            }
            catch (Exception ex)
            {
                isLoadingPeriods = false;
                PayrollGrid.ItemsSource = null;
                MessageBox.Show(
                    "Не удалось загрузить расчётные периоды из базы PayrollD.\n\n" + ex.Message,
                    "Ошибка подключения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void LoadPayrollEntries()
        {
            if (PeriodComboBox.SelectedValue == null)
            {
                PayrollGrid.ItemsSource = null;
                return;
            }

            try
            {
                int periodId = Convert.ToInt32(PeriodComboBox.SelectedValue);
                PayrollGrid.ItemsSource = repository.GetPayrollEntries(periodId);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить расчёт за выбранный период.\n\n" + ex.Message,
                    "Ошибка загрузки",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void PeriodComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!isLoadingPeriods)
                LoadPayrollEntries();
        }

        private void CreatePeriodButton_Click(object sender, RoutedEventArgs e)
        {
            if (PeriodStartPicker.SelectedDate == null || PeriodEndPicker.SelectedDate == null)
            {
                MessageBox.Show("Укажи начало и конец расчётного периода.");
                return;
            }

            try
            {
                int periodId = repository.CreatePayrollPeriod(
                    PeriodStartPicker.SelectedDate.Value,
                    PeriodEndPicker.SelectedDate.Value);

                LoadPeriods(periodId);
                MessageBox.Show(
                    "Расчётный период создан. В него добавлены активные сотрудники.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось создать расчётный период.\n\n" + ex.Message,
                    "Ошибка создания периода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            int? selectedPeriodId = PeriodComboBox.SelectedValue == null
                ? (int?)null
                : Convert.ToInt32(PeriodComboBox.SelectedValue);
            LoadPeriods(selectedPeriodId);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                PayrollGrid.CommitEdit(DataGridEditingUnit.Cell, true);
                PayrollGrid.CommitEdit(DataGridEditingUnit.Row, true);

                List<PayrollEntry> entries = PayrollGrid.ItemsSource as List<PayrollEntry>;
                if (entries == null)
                {
                    MessageBox.Show("Выбери расчётный период.");
                    return;
                }

                repository.SavePayrollEntries(entries);
                LoadPayrollEntries();

                MessageBox.Show(
                    "Расчёт сохранён.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить расчёт. Проверь, что удержание не больше оклада и премии.\n\n" + ex.Message,
                    "Ошибка сохранения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void PayrollGrid_AutoGeneratingColumn(
            object sender,
            DataGridAutoGeneratingColumnEventArgs e)
        {
            if (e.PropertyName == "PayrollEntryId")
            {
                e.Column.Visibility = Visibility.Collapsed;
                e.Column.IsReadOnly = true;
                return;
            }

            switch (e.PropertyName)
            {
                case "PeriodStart": e.Column.Header = "Начало периода"; break;
                case "PeriodEnd": e.Column.Header = "Конец периода"; break;
                case "LastName": e.Column.Header = "Фамилия"; break;
                case "FirstName": e.Column.Header = "Имя"; break;
                case "DepartmentName": e.Column.Header = "Отдел"; break;
                case "PositionName": e.Column.Header = "Должность"; break;
                case "BaseSalary": e.Column.Header = "Оклад"; break;
                case "Bonus": e.Column.Header = "Премия"; break;
                case "Deduction": e.Column.Header = "Удержание"; break;
                case "NetPay": e.Column.Header = "К выплате"; break;
            }

            bool canEdit = e.PropertyName == "Bonus" || e.PropertyName == "Deduction";
            e.Column.IsReadOnly = !canEdit;

            DataGridTextColumn textColumn = e.Column as DataGridTextColumn;
            Binding binding = textColumn?.Binding as Binding;
            if (binding == null)
                return;

            if (e.PropertyType == typeof(DateTime))
                binding.StringFormat = "dd.MM.yyyy";
            else if (e.PropertyType == typeof(decimal))
                binding.StringFormat = "N2";
        }
    }
}
