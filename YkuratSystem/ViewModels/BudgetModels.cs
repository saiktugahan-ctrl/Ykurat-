using System;
using System.Collections.Generic;

namespace YkuratSystem.ViewModels
{
    public class BudgetInfo
    {
        public decimal? MonthlyLimit { get; set; }
        public decimal Used { get; set; }

        public bool IsSet { get { return MonthlyLimit.HasValue; } }
        public decimal Remaining { get { return (MonthlyLimit ?? 0m) - Used; } }
    }

    public class BudgetChangeRow
    {
        public decimal Amount { get; set; }
        public DateTime DateSet { get; set; }
        public string Note { get; set; }
    }

    public class BudgetPageVM
    {
        public BudgetInfo Info { get; set; }
        public string MonthLabel { get; set; }
        public List<PurchaseOrderRow> Orders { get; set; }
        public List<BudgetChangeRow> History { get; set; }
    }
}