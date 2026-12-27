using System;

namespace PayrollApp.Models
{
    public class PayrollEntry
    {
        public int PayrollEntryId { get; set; }

        public DateTime PeriodStart { get; set; }

        public DateTime PeriodEnd { get; set; }

        public string LastName { get; set; }

        public string FirstName { get; set; }

        public string DepartmentName { get; set; }

        public string PositionName { get; set; }

        public decimal BaseSalary { get; set; }

        public decimal Bonus { get; set; }

        public decimal Deduction { get; set; }

        public decimal NetPay { get; set; }
    }
}