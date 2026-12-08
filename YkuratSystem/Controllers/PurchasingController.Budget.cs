using System;
using System.Linq;
using System.Web.Mvc;
using YkuratSystem.Models;
using YkuratSystem.ViewModels;

namespace YkuratSystem.Controllers
{
    public partial class PurchasingController
    {
        // Gives the Quote page the budget numbers
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (filterContext.ActionDescriptor.ActionName == "Quote")
            {
                ViewBag.Budget = GetBudget();
            }
            base.OnActionExecuting(filterContext);
        }

        // GET: Purchasing/Budget (Owner & Purchasing can view)
        public ActionResult Budget()
        {
            var now = DateTime.Now;
            var start = new DateTime(now.Year, now.Month, 1);
            var end = start.AddMonths(1);

            var orders = db.PurchaseOrders
                .Where(p => p.Status != "Cancelled" && p.DateCreated >= start && p.DateCreated < end)
                .OrderByDescending(p => p.Id)
                .Select(p => new PurchaseOrderRow
                {
                    Id = p.Id,
                    PoNumber = p.PoNumber,
                    RepFId = p.ReplenishmentFormId,
                    SupplierName = p.Supplier.Name,
                    ItemName = p.PurchaseOrderItems.Select(i => i.Item.Name).FirstOrDefault(),
                    Total = p.TotalAmount,
                    Status = p.Status,
                    DateCreated = p.DateCreated
                })
                .ToList();

            var history = db.BudgetSettings
                .OrderByDescending(b => b.Id)
                .Take(10)
                .Select(b => new BudgetChangeRow { Amount = b.MonthlyLimit, DateSet = b.DateSet, Note = b.Note })
                .ToList();

            return View(new BudgetPageVM
            {
                Info = GetBudget(),
                MonthLabel = start.ToString("MMMM yyyy"),
                Orders = orders,
                History = history
            });
        }

        // POST: Purchasing/BudgetSet (Owner ONLY sets the monthly budget)
        [HttpPost, ValidateAntiForgeryToken]
        [RequireRole("Owner")]
        public ActionResult BudgetSet(decimal? amount, string note)
        {
            if (amount == null || amount <= 0 || amount > 100000000m)
            {
                TempData["Error"] = "Enter a monthly budget greater than zero.";
            }
            else
            {
                var text = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
                if (text != null && text.Length > 200) text = text.Substring(0, 200);

                db.BudgetSettings.Add(new BudgetSetting
                {
                    MonthlyLimit = amount.Value,
                    DateSet = DateTime.Now,
                    Note = text
                });
                db.SaveChanges();
                TempData["Success"] = "Monthly budget updated.";
            }
            return RedirectToAction("Budget");
        }

        private BudgetInfo GetBudget()
        {
            var now = DateTime.Now;
            var start = new DateTime(now.Year, now.Month, 1);
            var end = start.AddMonths(1);

            var limit = db.BudgetSettings
                .OrderByDescending(b => b.Id)
                .Select(b => (decimal?)b.MonthlyLimit)
                .FirstOrDefault();

            var used = db.PurchaseOrders
                .Where(p => p.Status != "Cancelled" && p.DateCreated >= start && p.DateCreated < end)
                .Sum(p => (decimal?)p.TotalAmount) ?? 0m;

            return new BudgetInfo { MonthlyLimit = limit, Used = used };
        }
    }
}