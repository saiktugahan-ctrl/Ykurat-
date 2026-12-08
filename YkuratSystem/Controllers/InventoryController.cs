using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using YkuratSystem.Models;

namespace YkuratSystem.Controllers
{
    [RequireRole("Owner", "Inventory")]
    public class InventoryController : Controller
    {
        private YkuratDBEntities1 db = new YkuratDBEntities1();

        // GET: Inventory (Owner can view; Inventory can view & process)
        public ActionResult Index()
        {
            var approved = db.Requisitions
                .Where(r => r.Status == "Approved" || r.Status == "Pending")
                .OrderBy(r => r.DateNeeded)
                .ToList();
            return View(approved);
        }

        // GET: Inventory/Details/5 (Owner can view; Inventory can view & process)
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return RedirectToAction("Index");
            }

            var requisition = db.Requisitions.Find(id);
            if (requisition == null)
            {
                return HttpNotFound();
            }

            return View(requisition);
        }

        // POST: Inventory/Process/5 (Inventory ONLY)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Inventory")]
        public ActionResult Process(int id)
        {
            var requisition = db.Requisitions.Find(id);
            if (requisition == null)
            {
                return HttpNotFound();
            }

            // Only Approved requests can be processed
            if (requisition.Status != "Approved")
            {
                TempData["Error"] = "Only Approved requests can be processed.";
                return RedirectToAction("Index");
            }

            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    bool hasShortage = false;

                    foreach (var line in requisition.RequisitionItems)
                    {
                        var item = line.Item;
                        int stillNeeded = line.Quantity - line.QuantityReserved;
                        if (stillNeeded <= 0) continue;

                        int available = item.QuantityOnHand - item.QuantityReserved;
                        if (available < 0) available = 0;

                        int toReserve = stillNeeded <= available ? stillNeeded : available;

                        // Reserve what we can
                        line.QuantityReserved += toReserve;
                        item.QuantityReserved += toReserve;

                        // Record the shortage as a Replenishment Form (RepF)
                        int shortage = stillNeeded - toReserve;
                        if (shortage > 0)
                        {
                            hasShortage = true;
                            db.ReplenishmentForms.Add(new ReplenishmentForm
                            {
                                RequisitionId = requisition.Id,
                                ItemId = item.Id,
                                ShortageQuantity = shortage,
                                DateCreated = System.DateTime.Now,
                                Status = "Open"
                            });
                        }
                    }

                    if (hasShortage)
                    {
                        requisition.Status = "Pending";
                    }

                    db.SaveChanges();
                    tx.Commit();

                    TempData["Message"] = hasShortage
                        ? "Stock was not enough. Available quantity reserved, Replenishment Form created, status set to Pending."
                        : "Stock reserved. The request is ready for Delivery to issue.";
                }
                catch
                {
                    tx.Rollback();
                    TempData["Error"] = "Something went wrong. Nothing was changed.";
                }
            }

            return RedirectToAction("Index");
        }

        // GET: Inventory/Replenishments (Owner & Inventory can view)
        public ActionResult Replenishments()
        {
            var repfs = db.ReplenishmentForms
                .Include(r => r.Item)
                .Include(r => r.Requisition)
                .OrderByDescending(r => r.DateCreated)
                .ToList();
            return View(repfs);
        }

        // POST: Inventory/Receive (Inventory ONLY)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Inventory")]
        public ActionResult Receive(int itemId, int quantity)
        {
            var service = new InventoryService(db);
            var error = service.ReceiveStock(itemId, quantity);
            TempData[error == null ? "Message" : "Error"] = error ?? "Stock received and added to On Hand.";

            // Try to fill any Pending requests with the new stock
            if (error == null)
            {
                var pendingIds = db.Requisitions.Where(r => r.Status == "Pending").Select(r => r.Id).ToList();
                foreach (var pid in pendingIds)
                {
                    service.AllocateToRequisition(pid);
                }
            }
            return RedirectToAction("Index", "Items");
        }

        // POST: Inventory/Issue/5 (Inventory ONLY)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Inventory")]
        public ActionResult Issue(int id)
        {
            var service = new InventoryService(db);
            var error = service.IssueStock(id);
            TempData[error == null ? "Message" : "Error"] = error ?? "Item issued. Stock deducted and requisition closed.";
            return RedirectToAction("Index");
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