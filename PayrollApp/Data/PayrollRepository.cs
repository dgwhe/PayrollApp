using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using PayrollApp.Models;

namespace PayrollApp.Data
{
    public class PayrollRepository
    {
        private readonly string connectionString =
            @"Data Source=WIN-G6ECG0IFSRD;Initial Catalog=PayrollD;Integrated Security=True;";

        public List<PayrollPeriod> GetPayrollPeriods()
        {
            List<PayrollPeriod> periods = new List<PayrollPeriod>();
            const string query = @"
                SELECT PayrollPeriodId, PeriodStart, PeriodEnd, Status
                FROM PayrollPeriods
                ORDER BY PeriodStart DESC, PayrollPeriodId DESC;";

            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlCommand command = new SqlCommand(query, connection))
            {
                connection.Open();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        periods.Add(new PayrollPeriod
                        {
                            PayrollPeriodId = reader.GetInt32(0),
                            PeriodStart = reader.GetDateTime(1),
                            PeriodEnd = reader.GetDateTime(2),
                            Status = reader.GetString(3)
                        });
                    }
                }
            }

            return periods;
        }

        public int CreatePayrollPeriod(DateTime periodStart, DateTime periodEnd)
        {
            if (periodEnd.Date < periodStart.Date)
                throw new ArgumentException("Конец периода не может быть раньше его начала.");

            const string findExistingQuery = @"
                SELECT PayrollPeriodId
                FROM PayrollPeriods
                WHERE PeriodStart = @PeriodStart AND PeriodEnd = @PeriodEnd;";

            const string insertPeriodQuery = @"
                INSERT INTO PayrollPeriods (PeriodStart, PeriodEnd, Status)
                VALUES (@PeriodStart, @PeriodEnd, N'Открыт');
                SELECT CAST(SCOPE_IDENTITY() AS int);";

            const string insertEntriesQuery = @"
                INSERT INTO PayrollEntries
                    (PayrollPeriodId, EmployeeId, BaseSalary, Bonus, Deduction, Comment)
                SELECT
                    @PayrollPeriodId,
                    e.EmployeeId,
                    e.BaseSalary,
                    0.00,
                    0.00,
                    N'Начальный расчёт'
                FROM Employees e
                WHERE e.IsActive = 1
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM PayrollEntries pe
                      WHERE pe.PayrollPeriodId = @PayrollPeriodId
                        AND pe.EmployeeId = e.EmployeeId
                  );";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        int periodId;
                        using (SqlCommand findCommand =
                               new SqlCommand(findExistingQuery, connection, transaction))
                        {
                            findCommand.Parameters.Add("@PeriodStart", SqlDbType.Date).Value = periodStart.Date;
                            findCommand.Parameters.Add("@PeriodEnd", SqlDbType.Date).Value = periodEnd.Date;
                            object existingId = findCommand.ExecuteScalar();
                            if (existingId != null)
                                throw new InvalidOperationException("Такой расчётный период уже существует.");
                        }

                        using (SqlCommand insertCommand =
                               new SqlCommand(insertPeriodQuery, connection, transaction))
                        {
                            insertCommand.Parameters.Add("@PeriodStart", SqlDbType.Date).Value = periodStart.Date;
                            insertCommand.Parameters.Add("@PeriodEnd", SqlDbType.Date).Value = periodEnd.Date;
                            periodId = Convert.ToInt32(insertCommand.ExecuteScalar());
                        }

                        using (SqlCommand entriesCommand =
                               new SqlCommand(insertEntriesQuery, connection, transaction))
                        {
                            entriesCommand.Parameters.Add("@PayrollPeriodId", SqlDbType.Int).Value = periodId;
                            entriesCommand.ExecuteNonQuery();
                        }

                        transaction.Commit();
                        return periodId;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public List<PayrollEntry> GetPayrollEntries(int payrollPeriodId)
        {
            List<PayrollEntry> entries = new List<PayrollEntry>();
            const string query = @"
                SELECT
                    pe.PayrollEntryId,
                    pp.PeriodStart,
                    pp.PeriodEnd,
                    e.LastName,
                    e.FirstName,
                    d.DepartmentName,
                    p.PositionName,
                    pe.BaseSalary,
                    pe.Bonus,
                    pe.Deduction,
                    pe.NetPay
                FROM PayrollEntries pe
                JOIN PayrollPeriods pp ON pp.PayrollPeriodId = pe.PayrollPeriodId
                JOIN Employees e ON e.EmployeeId = pe.EmployeeId
                JOIN Departments d ON d.DepartmentId = e.DepartmentId
                JOIN Positions p ON p.PositionId = e.PositionId
                WHERE pp.PayrollPeriodId = @PayrollPeriodId
                ORDER BY e.LastName, e.FirstName;";

            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlCommand command = new SqlCommand(query, connection))
            {
                command.Parameters.Add("@PayrollPeriodId", SqlDbType.Int).Value = payrollPeriodId;
                connection.Open();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        entries.Add(new PayrollEntry
                        {
                            PayrollEntryId = reader.GetInt32(reader.GetOrdinal("PayrollEntryId")),
                            PeriodStart = reader.GetDateTime(reader.GetOrdinal("PeriodStart")),
                            PeriodEnd = reader.GetDateTime(reader.GetOrdinal("PeriodEnd")),
                            LastName = reader.GetString(reader.GetOrdinal("LastName")),
                            FirstName = reader.GetString(reader.GetOrdinal("FirstName")),
                            DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                            PositionName = reader.GetString(reader.GetOrdinal("PositionName")),
                            BaseSalary = reader.GetDecimal(reader.GetOrdinal("BaseSalary")),
                            Bonus = reader.GetDecimal(reader.GetOrdinal("Bonus")),
                            Deduction = reader.GetDecimal(reader.GetOrdinal("Deduction")),
                            NetPay = reader.GetDecimal(reader.GetOrdinal("NetPay"))
                        });
                    }
                }
            }

            return entries;
        }

        public void SavePayrollEntries(IEnumerable<PayrollEntry> entries)
        {
            const string query = @"
                UPDATE PayrollEntries
                SET Bonus = @Bonus, Deduction = @Deduction
                WHERE PayrollEntryId = @PayrollEntryId;";

            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlCommand command = new SqlCommand(query, connection))
            {
                SqlParameter bonusParameter = command.Parameters.Add("@Bonus", SqlDbType.Decimal);
                bonusParameter.Precision = 12;
                bonusParameter.Scale = 2;

                SqlParameter deductionParameter = command.Parameters.Add("@Deduction", SqlDbType.Decimal);
                deductionParameter.Precision = 12;
                deductionParameter.Scale = 2;

                command.Parameters.Add("@PayrollEntryId", SqlDbType.Int);
                connection.Open();

                foreach (PayrollEntry entry in entries)
                {
                    command.Parameters["@Bonus"].Value = entry.Bonus;
                    command.Parameters["@Deduction"].Value = entry.Deduction;
                    command.Parameters["@PayrollEntryId"].Value = entry.PayrollEntryId;
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}
