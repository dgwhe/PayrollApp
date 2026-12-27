using System;

namespace PayrollApp.Models
{
    public class PayrollPeriod
    {
        public int PayrollPeriodId { get; set; }
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        public string Status { get; set; }

        public string DisplayName
        {
            get
            {
                return PeriodStart.ToString("dd.MM.yyyy") + " — "
                    + PeriodEnd.ToString("dd.MM.yyyy") + " (" + Status + ")";
            }
        }
    }
}
