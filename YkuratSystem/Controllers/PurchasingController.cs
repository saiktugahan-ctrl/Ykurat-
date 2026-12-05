using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using YkuratSystem.Models;
using YkuratSystem.ViewModels;

namespace YkuratSystem.Controllers
{
    public class PurchasingController : Controller
    {
        private YkuratDBEntities1 db = new YkuratDBEntities1();

        // 1. Open Replenishment Forms from Inventory (connector A)
        public ActionResult Index()
        {
            var rows = db.ReplenishmentForms
                .Where(r => r.Status == "Open")
                .OrderByDescending(r => r.Id)
                .Select(r => new RepFRow
                {
                    Id = r.Id,
                    RequisitionId = r.RequisitionId,
                    ItemName = r.Item.Name,
                    Qty = r.ShortageQuantity,
                    RequestedBy = r.Requisition.RequesterName,
                    DateNeeded = r.Requisition.DateNeeded,
                    QuoteCount = r.SupplierQuotations.Count(),
                    PoNumber = r.PurchaseOrders
                                .Where(p => p.Status != "Cancelled")
                                .Select(p => p.PoNumber)
                                .FirstOrDefault()
                })
                .ToList();
            return View(rows);
        }

        // 2. Record and compare quotations
        public ActionResult Quote(int id)
        {
            var vm = BuildQuoteVm(id);
            if (vm == null) return HttpNotFound();
            return View(vm);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult AddQuote(int id, int? supplierId, decimal? unitPrice, string specs, int? leadDays)
        {
            var repf = db.ReplenishmentForms.Find(id);
            if (repf == null) return HttpNotFound();

            if (!CanChange(repf))
                TempData["Error"] = "This request can no longer be changed.";
            else if (supplierId == null)
                TempData["Error"] = "Choose a supplier.";
            else if (unitPrice == null || unitPrice <= 0)
                TempData["Error"] = "Enter a price greater than zero.";
            else if (db.SupplierQuotations.Count(q => q.ReplenishmentFormId == id) >= 3)
                TempData["Error"] = "You can record up to 3 quotations per request.";
            else if (db.SupplierQuotations.Any(q => q.ReplenishmentFormId == id && q.SupplierId == supplierId))
                TempData["Error"] = "That supplier already has a quotation for this request.";
            else if (!db.Suppliers.Any(s => s.Id == supplierId && s.IsActive))
                TempData["Error"] = "That supplier is not available.";
            else
            {
                db.SupplierQuotations.Add(new SupplierQuotation
                {
                    ReplenishmentFormId = id,
                    SupplierId = supplierId.Value,
                    UnitPrice = unitPrice.Value,
                    Specifications = specs,
                    LeadTimeDays = leadDays ?? 1,
                    DateRecorded = DateTime.Now,
                    IsSelected = false
                });
                db.SaveChanges();
                TempData["Success"] = "Quotation saved.";
            }
            return RedirectToAction("Quote", new { id = id });
        }

        // 3. Owner approves -> official Purchase Order (connector B to Delivery)
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult GeneratePO(int id, int? quotationId, string paymentMethod)
        {
            var repf = db.ReplenishmentForms.Find(id);
            if (repf == null) return HttpNotFound();

            var quotes = db.SupplierQuotations.Where(q => q.ReplenishmentFormId == id).ToList();
            var chosen = quotes.FirstOrDefault(q => q.Id == quotationId);

            if (!CanChange(repf))
                TempData["Error"] = "This request can no longer be changed.";
            else if (quotes.Count < 2)
                TempData["Error"] = "Record at least 2 supplier quotations first.";
            else if (chosen == null)
                TempData["Error"] = "Select the supplier you want to order from.";
            else if (paymentMethod != "COD" && paymentMethod != "Bank transfer")
                TempData["Error"] = "Choose a payment method.";
            else
            {
                foreach (var q in quotes) q.IsSelected = (q.Id == chosen.Id);

                var nextId = (db.PurchaseOrders.Max(p => (int?)p.Id) ?? 0) + 1;
                var po = new PurchaseOrder
                {
                    PoNumber = "PO-" + DateTime.Now.Year + "-" + nextId.ToString("0000"),
                    ReplenishmentFormId = id,
                    SupplierId = chosen.SupplierId,
                    TotalAmount = chosen.UnitPrice * repf.ShortageQuantity,
                    PaymentMethod = paymentMethod,
                    Status = "Ordered",
                    DateCreated = DateTime.Now
                };
                po.PurchaseOrderItems.Add(new PurchaseOrderItem
                {
                    ItemId = repf.ItemId,
                    Quantity = repf.ShortageQuantity,
                    UnitPrice = chosen.UnitPrice
                });
                db.PurchaseOrders.Add(po);
                db.SaveChanges();

                TempData["Success"] = "Purchase order " + po.PoNumber + " created.";
                return RedirectToAction("Orders");
            }
            return RedirectToAction("Quote", new { id = id });
        }

        // 4. Owner does not approve -> back to Requisition as "Returned" (connector C)
        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Reject(int id, string reason)
        {
            var repf = db.ReplenishmentForms.Find(id);
            if (repf == null) return HttpNotFound();

            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Write the reason so the requester knows why.";
                return RedirectToAction("Quote", new { id = id });
            }
            if (!CanChange(repf))
            {
                TempData["Error"] = "This request can no longer be changed.";
                return RedirectToAction("Quote", new { id = id });
            }

            var req = db.Requisitions.Find(repf.RequisitionId);
            if (req == null || req.Status != "Pending")
            {
                TempData["Error"] = "The requisition is no longer Pending, so it cannot be returned.";
                return RedirectToAction("Quote", new { id = id });
            }

            var text = reason.Trim();
            if (text.Length > 200) text = text.Substring(0, 200);
            req.Status = "Returned";
            req.RejectReason = text;

            // give back the stock that Inventory reserved for this requisition
            var lines = db.RequisitionItems.Where(l => l.RequisitionId == req.Id && l.QuantityReserved > 0).ToList();
            foreach (var line in lines)
            {
                var item = db.Items.Find(line.ItemId);
                if (item != null) item.QuantityReserved = Math.Max(0, item.QuantityReserved - line.QuantityReserved);
                line.QuantityReserved = 0;
            }

            // close every open RepF of this requisition
            var openRepfs = db.ReplenishmentForms.Where(rf => rf.RequisitionId == req.Id && rf.Status == "Open").ToList();
            foreach (var rf in openRepfs) rf.Status = "Closed";

            db.SaveChanges();
            TempData["Success"] = "Request returned to the requester with your reason.";
            return RedirectToAction("Index");
        }

        // 5. Purchase orders list (Delivery will read these)
        public ActionResult Orders()
        {
            var rows = db.PurchaseOrders
                .OrderByDescending(p => p.Id)
                .Select(p => new PurchaseOrderRow
                {
                    Id = p.Id,
                    PoNumber = p.PoNumber,
                    RepFId = p.ReplenishmentFormId,
                    SupplierName = p.Supplier.Name,
                    ItemName = p.PurchaseOrderItems.Select(i => i.Item.Name).FirstOrDefault(),
                    Qty = p.PurchaseOrderItems.Sum(i => (int?)i.Quantity) ?? 0,
                    Total = p.TotalAmount,
                    PaymentMethod = p.PaymentMethod,
                    Status = p.Status,
                    DateCreated = p.DateCreated
                })
                .ToList();
            return View(rows);
        }

        // ---------- helpers ----------
        private bool CanChange(ReplenishmentForm repf)
        {
            return repf.Status == "Open" &&
                   !db.PurchaseOrders.Any(p => p.ReplenishmentFormId == repf.Id && p.Status != "Cancelled");
        }

        private QuoteVM BuildQuoteVm(int id)
        {
            var repf = db.ReplenishmentForms
                .Include(r => r.Item)
                .Include(r => r.Requisition)
                .FirstOrDefault(r => r.Id == id);
            if (repf == null) return null;

            var quotes = db.SupplierQuotations
                .Where(q => q.ReplenishmentFormId == id)
                .OrderBy(q => q.UnitPrice)
                .Select(q => new QuoteRow
                {
                    Id = q.Id,
                    SupplierId = q.SupplierId,
                    SupplierName = q.Supplier.Name,
                    UnitPrice = q.UnitPrice,
                    Specs = q.Specifications,
                    LeadDays = q.LeadTimeDays,
                    IsSelected = q.IsSelected
                })
                .ToList();

            var quotedIds = quotes.Select(q => q.SupplierId).ToList();
            var suppliers = db.Suppliers
                .Where(s => s.IsActive && !quotedIds.Contains(s.Id))
                .OrderBy(s => s.Name)
                .ToList()
                .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.Name })
                .ToList();

            var poNumber = db.PurchaseOrders
                .Where(p => p.ReplenishmentFormId == id && p.Status != "Cancelled")
                .Select(p => p.PoNumber)
                .FirstOrDefault();

            return new QuoteVM
            {
                RepFId = repf.Id,
                RepFStatus = repf.Status,
                ItemName = repf.Item.Name,
                Qty = repf.ShortageQuantity,
                RequisitionId = repf.RequisitionId,
                RequestedBy = repf.Requisition.RequesterName,
                Purpose = repf.Requisition.Purpose,
                DateNeeded = repf.Requisition.DateNeeded,
                PoNumber = poNumber,
                Quotes = quotes,
                Suppliers = suppliers
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}