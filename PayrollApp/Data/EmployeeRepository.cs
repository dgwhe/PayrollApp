using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using PayrollApp.Models;

namespace PayrollApp.Data
{
    public class EmployeeRepository
    {
        private readonly string connectionString =
            @"Data Source=WIN-G6ECG0IFSRD;Initial Catalog=PayrollD;Integrated Security=True;";

        public List<Employee> GetAllEmployees()
        {
            List<Employee> employees = new List<Employee>();

            string query = @"
                SELECT
                    e.EmployeeId,
                    e.LastName,
                    e.FirstName,
                    e.MiddleName,
                    e.BirthDate,
                    e.HireDate,
                    e.DepartmentId,
                    d.DepartmentName,
                    e.PositionId,
                    p.PositionName,
                    e.BaseSalary,
                    e.IsActive
                FROM Employees e
                JOIN Departments d
                    ON d.DepartmentId = e.DepartmentId
                JOIN Positions p
                    ON p.PositionId = e.PositionId
                ORDER BY e.LastName, e.FirstName;";

            using (SqlConnection connection =
                   new SqlConnection(connectionString))
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        Employee employee = new Employee
                        {
                            EmployeeId = reader.GetInt32(
                                reader.GetOrdinal("EmployeeId")),
                            LastName = reader.GetString(
                                reader.GetOrdinal("LastName")),
                            FirstName = reader.GetString(
                                reader.GetOrdinal("FirstName")),
                            MiddleName = reader.IsDBNull(
                                reader.GetOrdinal("MiddleName"))
                                ? null
                                : reader.GetString(
                                    reader.GetOrdinal("MiddleName")),
                            BirthDate = reader.IsDBNull(
                                reader.GetOrdinal("BirthDate"))
                                ? (DateTime?)null
                                : reader.GetDateTime(
                                    reader.GetOrdinal("BirthDate")),
                            HireDate = reader.GetDateTime(
                                reader.GetOrdinal("HireDate")),
                            DepartmentId = reader.GetInt32(
                                reader.GetOrdinal("DepartmentId")),
                            DepartmentName = reader.GetString(
                                reader.GetOrdinal("DepartmentName")),
                            PositionId = reader.GetInt32(
                                reader.GetOrdinal("PositionId")),
                            PositionName = reader.GetString(
                                reader.GetOrdinal("PositionName")),
                            BaseSalary = reader.GetDecimal(
                                reader.GetOrdinal("BaseSalary")),
                            IsActive = reader.GetBoolean(
                                reader.GetOrdinal("IsActive"))
                        };

                        employees.Add(employee);
                    }
                }
            }

            return employees;
        }

        public List<KeyValuePair<int, string>> GetDepartments()
        {
            List<KeyValuePair<int, string>> departments =
                new List<KeyValuePair<int, string>>();

            string query = @"
                SELECT DepartmentId, DepartmentName
                FROM Departments
                ORDER BY DepartmentName;";

            using (SqlConnection connection =
                   new SqlConnection(connectionString))
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        departments.Add(
                            new KeyValuePair<int, string>(
                                reader.GetInt32(0),
                                reader.GetString(1)));
                    }
                }
            }

            return departments;
        }

        public List<KeyValuePair<int, string>> GetPositions()
        {
            List<KeyValuePair<int, string>> positions =
                new List<KeyValuePair<int, string>>();

            string query = @"
                SELECT PositionId, PositionName
                FROM Positions
                ORDER BY PositionName;";

            using (SqlConnection connection =
                   new SqlConnection(connectionString))
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        positions.Add(
                            new KeyValuePair<int, string>(
                                reader.GetInt32(0),
                                reader.GetString(1)));
                    }
                }
            }

            return positions;
        }

        public void SaveEmployee(Employee employee)
        {
            bool isNewEmployee = employee.EmployeeId == 0;

            string query;

            if (isNewEmployee)
            {
                query = @"
                    INSERT INTO Employees
                    (
                        LastName,
                        FirstName,
                        MiddleName,
                        BirthDate,
                        HireDate,
                        DepartmentId,
                        PositionId,
                        BaseSalary,
                        IsActive
                    )
                    VALUES
                    (
                        @LastName,
                        @FirstName,
                        @MiddleName,
                        @BirthDate,
                        @HireDate,
                        @DepartmentId,
                        @PositionId,
                        @BaseSalary,
                        @IsActive
                    );";
            }
            else
            {
                query = @"
                    UPDATE Employees
                    SET
                        LastName = @LastName,
                        FirstName = @FirstName,
                        MiddleName = @MiddleName,
                        BirthDate = @BirthDate,
                        HireDate = @HireDate,
                        DepartmentId = @DepartmentId,
                        PositionId = @PositionId,
                        BaseSalary = @BaseSalary,
                        IsActive = @IsActive
                    WHERE EmployeeId = @EmployeeId;";
            }

            using (SqlConnection connection =
                   new SqlConnection(connectionString))
            using (SqlCommand command =
                   new SqlCommand(query, connection))
            {
                command.Parameters.Add(
                    "@LastName", SqlDbType.NVarChar, 100).Value =
                    employee.LastName;

                command.Parameters.Add(
                    "@FirstName", SqlDbType.NVarChar, 100).Value =
                    employee.FirstName;

                command.Parameters.Add(
                    "@MiddleName", SqlDbType.NVarChar, 100).Value =
                    (object)employee.MiddleName ?? DBNull.Value;

                command.Parameters.Add(
                    "@BirthDate", SqlDbType.Date).Value =
                    (object)employee.BirthDate ?? DBNull.Value;

                command.Parameters.Add(
                    "@HireDate", SqlDbType.Date).Value =
                    employee.HireDate;

                command.Parameters.Add(
                    "@DepartmentId", SqlDbType.Int).Value =
                    employee.DepartmentId;

                command.Parameters.Add(
                    "@PositionId", SqlDbType.Int).Value =
                    employee.PositionId;

                SqlParameter salaryParameter =
                    command.Parameters.Add(
                        "@BaseSalary", SqlDbType.Decimal);
                salaryParameter.Precision = 12;
                salaryParameter.Scale = 2;
                salaryParameter.Value = employee.BaseSalary;

                command.Parameters.Add(
                    "@IsActive", SqlDbType.Bit).Value =
                    employee.IsActive;

                if (!isNewEmployee)
                {
                    command.Parameters.Add(
                        "@EmployeeId", SqlDbType.Int).Value =
                        employee.EmployeeId;
                }

                connection.Open();
                command.ExecuteNonQuery();
            }
        }
    }
}