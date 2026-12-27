using System;

namespace PayrollApp.Models
{
    public class Employee
    {
        public int EmployeeId { get; set; }

        public string LastName { get; set; }

        public string FirstName { get; set; }

        public string MiddleName { get; set; }

        public DateTime? BirthDate { get; set; }

        public DateTime HireDate { get; set; }

        public int DepartmentId { get; set; }

        public string DepartmentName { get; set; }

        public int PositionId { get; set; }

        public string PositionName { get; set; }

        public decimal BaseSalary { get; set; }

        public bool IsActive { get; set; }
    }
}