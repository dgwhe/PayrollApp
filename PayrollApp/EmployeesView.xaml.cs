using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using PayrollApp.Data;
using PayrollApp.Models;

namespace PayrollApp
{
    public partial class EmployeesView : UserControl
    {
        private readonly EmployeeRepository repository =
            new EmployeeRepository();
        private int editingEmployeeId;

        public EmployeesView()
        {
            InitializeComponent();
            LoadLookups();
            ClearForm();
            LoadEmployees();
        }

        private void LoadLookups()
        {
            try
            {
                DepartmentComboBox.ItemsSource = repository.GetDepartments();
                PositionComboBox.ItemsSource = repository.GetPositions();
                DepartmentComboBox.SelectedIndex = 0;
                PositionComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить отделы и должности.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadEmployees()
        {
            try
            {
                EmployeeGrid.ItemsSource = repository.GetAllEmployees();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить список сотрудников.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearForm()
        {
            LastNameTextBox.Clear();
            FirstNameTextBox.Clear();
            MiddleNameTextBox.Clear();
            BirthDatePicker.SelectedDate = null;
            HireDatePicker.SelectedDate = DateTime.Today;
            SalaryTextBox.Clear();
            IsActiveCheckBox.IsChecked = true;

            if (DepartmentComboBox.Items.Count > 0)
                DepartmentComboBox.SelectedIndex = 0;
            if (PositionComboBox.Items.Count > 0)
                PositionComboBox.SelectedIndex = 0;
        }

        private void NewEmployeeButton_Click(object sender, RoutedEventArgs e)
        {
            editingEmployeeId = 0;
            EmployeeGrid.SelectedItem = null;
            ClearForm();
            LastNameTextBox.Focus();
        }

        private void EmployeeGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            Employee employee = EmployeeGrid.SelectedItem as Employee;
            if (employee == null)
                return;

            editingEmployeeId = employee.EmployeeId;
            LastNameTextBox.Text = employee.LastName;
            FirstNameTextBox.Text = employee.FirstName;
            MiddleNameTextBox.Text = employee.MiddleName;
            BirthDatePicker.SelectedDate = employee.BirthDate;
            HireDatePicker.SelectedDate = employee.HireDate;
            DepartmentComboBox.SelectedValue = employee.DepartmentId;
            PositionComboBox.SelectedValue = employee.PositionId;
            SalaryTextBox.Text = employee.BaseSalary.ToString("0.00", CultureInfo.CurrentCulture);
            IsActiveCheckBox.IsChecked = employee.IsActive;
        }

        private void SaveEmployeeButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LastNameTextBox.Text)
                || string.IsNullOrWhiteSpace(FirstNameTextBox.Text))
            {
                MessageBox.Show("Заполни фамилию и имя сотрудника.");
                return;
            }

            if (DepartmentComboBox.SelectedValue == null || PositionComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выбери отдел и должность.");
                return;
            }

            decimal salary;
            if (!decimal.TryParse(SalaryTextBox.Text, NumberStyles.Number,
                    CultureInfo.CurrentCulture, out salary) || salary < 0)
            {
                MessageBox.Show("Введи корректный оклад. Например: 65000 или 65000,50.");
                return;
            }

            if (HireDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Укажи дату приёма на работу.");
                return;
            }

            Employee employee = new Employee
            {
                EmployeeId = editingEmployeeId,
                LastName = LastNameTextBox.Text.Trim(),
                FirstName = FirstNameTextBox.Text.Trim(),
                MiddleName = string.IsNullOrWhiteSpace(MiddleNameTextBox.Text)
                    ? null : MiddleNameTextBox.Text.Trim(),
                BirthDate = BirthDatePicker.SelectedDate,
                HireDate = HireDatePicker.SelectedDate.Value,
                DepartmentId = Convert.ToInt32(DepartmentComboBox.SelectedValue),
                PositionId = Convert.ToInt32(PositionComboBox.SelectedValue),
                BaseSalary = salary,
                IsActive = IsActiveCheckBox.IsChecked == true
            };

            try
            {
                repository.SaveEmployee(employee);
                MessageBox.Show("Данные сотрудника сохранены.", "Готово",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                editingEmployeeId = 0;
                LoadEmployees();
                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить сотрудника.\n\n" + ex.Message,
                    "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeactivateEmployeeButton_Click(object sender, RoutedEventArgs e)
        {
            Employee employee = EmployeeGrid.SelectedItem as Employee;
            if (employee == null)
            {
                MessageBox.Show("Сначала выбери сотрудника в таблице.");
                return;
            }

            MessageBoxResult answer = MessageBox.Show("Пометить сотрудника как уволенного?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes)
                return;

            employee.IsActive = false;
            try
            {
                repository.SaveEmployee(employee);
                LoadEmployees();
                ClearForm();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось изменить статус сотрудника.\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshEmployeesButton_Click(object sender, RoutedEventArgs e)
        {
            LoadLookups();
            LoadEmployees();
            ClearForm();
        }

        private void EmployeeGrid_AutoGeneratingColumn(object sender,
            DataGridAutoGeneratingColumnEventArgs e)
        {
            if (e.PropertyName == "EmployeeId" || e.PropertyName == "DepartmentId"
                || e.PropertyName == "PositionId")
            {
                e.Column.Visibility = Visibility.Collapsed;
                return;
            }

            switch (e.PropertyName)
            {
                case "LastName": e.Column.Header = "Фамилия"; break;
                case "FirstName": e.Column.Header = "Имя"; break;
                case "MiddleName": e.Column.Header = "Отчество"; break;
                case "BirthDate": e.Column.Header = "Дата рождения"; break;
                case "HireDate": e.Column.Header = "Дата приёма"; break;
                case "DepartmentName": e.Column.Header = "Отдел"; break;
                case "PositionName": e.Column.Header = "Должность"; break;
                case "BaseSalary": e.Column.Header = "Оклад"; break;
                case "IsActive": e.Column.Header = "Работает"; break;
            }

            DataGridTextColumn textColumn = e.Column as DataGridTextColumn;
            Binding binding = textColumn?.Binding as Binding;
            if (binding == null)
                return;

            if (e.PropertyType == typeof(DateTime) || e.PropertyType == typeof(DateTime?))
                binding.StringFormat = "dd.MM.yyyy";
            else if (e.PropertyType == typeof(decimal))
                binding.StringFormat = "N2";
        }
    }
}
