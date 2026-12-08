using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using YkuratSystem.Models;

namespace YkuratSystem.Controllers
{
    [RequireRole("Owner", "Inventory")]
    public class DeliveryController : Controller
    {
        private readonly YkuratDBEntities1 db = new YkuratDBEntities1();

        // GET: Delivery (Owner & Inventory can view)
        public ActionResult Index()
        {
            var vm = new DeliveryIndexVM
            {
                OrderedPurchaseOrders = db.PurchaseOrders
                    .Include(p => p.Supplier)
                    .Include(p => p.ReplenishmentForm)
                    .Include(p => p.PurchaseOrderItems.Select(i => i.Item))
                    .Where(p => p.Status == "Ordered")
                    .OrderBy(p => p.DateCreated)
                    .ToList(),
                DeliveryReceipts = db.DeliveryReceipts
                    .Include(d => d.PurchaseOrder.Supplier)
                    .Include(d => d.DeliveryReceiptItems.Select(i => i.Item))
                    .OrderByDescending(d => d.DateReceived)
                    .ToList()
            };

            return View(vm);
        }

        // GET: Delivery/Receive/5 (Inventory ONLY)
        [RequireRole("Inventory")]
        public ActionResult Receive(int? id)
        {
            if (id == null)
            {
                return RedirectToAction("Index");
            }

            var po = db.PurchaseOrders
                .Include(p => p.Supplier)
                .Include(p => p.PurchaseOrderItems.Select(i => i.Item))
                .FirstOrDefault(p => p.Id == id.Value);

            if (po == null)
            {
                return HttpNotFound();
            }

            if (po.Status != "Ordered")
            {
                TempData["Error"] = "Only Ordered Purchase Orders can be received (current status: " + po.Status + ").";
                return RedirectToAction("Index");
            }

            var vm = new DeliveryReceiveVM
            {
                PurchaseOrderId = po.Id,
                PoNumber = po.PoNumber,
                SupplierName = po.Supplier != null ? po.Supplier.Name : "Supplier #" + po.SupplierId,
                ReceivedBy = AuthSession.FullName(Session),
                Lines = po.PurchaseOrderItems.Select(poi => new DeliveryReceiveLineVM
                {
                    ItemId = poi.ItemId,
                    ItemName = poi.Item != null ? poi.Item.Name : "Item #" + poi.ItemId,
                    ItemType = poi.Item != null ? poi.Item.Type : "",
                    OrderedQuantity = poi.Quantity,
                    QuantityDelivered = poi.Quantity,
                    QuantityAccepted = poi.Quantity,
                    QuantityRejected = 0
                }).ToList()
            };

            return View(vm);
        }

        // POST: Delivery/Receive (Inventory ONLY — ReceivedBy locked server-side)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Inventory")]
        public ActionResult Receive(DeliveryReceiveVM vm)
        {
            var po = db.PurchaseOrders
                .Include(p => p.Supplier)
                .Include(p => p.ReplenishmentForm)
                .Include(p => p.PurchaseOrderItems.Select(i => i.Item))
                .FirstOrDefault(p => p.Id == vm.PurchaseOrderId);

            if (po == null)
            {
                return HttpNotFound();
            }

            if (po.Status != "Ordered")
            {
                TempData["Error"] = "This Purchase Order is no longer open for delivery.";
                return RedirectToAction("Index");
            }

            vm.PoNumber = po.PoNumber;
            vm.SupplierName = po.Supplier != null ? po.Supplier.Name : "Supplier #" + po.SupplierId;
            vm.ReceivedBy = AuthSession.FullName(Session);
            ModelState.Remove("ReceivedBy");

            if (vm.Lines == null || !vm.Lines.Any())
            {
                ModelState.AddModelError("", "No delivery item lines were submitted.");
            }
            else
            {
                var poItemMap = po.PurchaseOrderItems.ToDictionary(i => i.ItemId);
                for (int i = 0; i < vm.Lines.Count; i++)
                {
                    var line = vm.Lines[i];
                    if (poItemMap.ContainsKey(line.ItemId))
                    {
                        var poi = poItemMap[line.ItemId];
                        line.ItemName = poi.Item != null ? poi.Item.Name : "Item #" + poi.ItemId;
                        line.ItemType = poi.Item != null ? poi.Item.Type : "";
                        line.OrderedQuantity = poi.Quantity;
                    }

                    if (line.QuantityDelivered < 0 || line.QuantityAccepted < 0 || line.QuantityRejected < 0)
                    {
                        ModelState.AddModelError("", "Quantities cannot be negative.");
                    }
                    else if (line.QuantityAccepted + line.QuantityRejected != line.QuantityDelivered)
                    {
                        ModelState.AddModelError("",
                            (line.ItemName ?? "Item") + ": Accepted (" + line.QuantityAccepted + ") + Rejected (" + line.QuantityRejected + ") must equal Delivered (" + line.QuantityDelivered + ").");
                    }
                }

                if (vm.Lines.All(l => l.QuantityDelivered == 0))
                {
                    ModelState.AddModelError("", "Enter at least one delivered item quantity greater than 0.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    var dr = new DeliveryReceipt
                    {
                        DrNumber = GenerateDrNumber(),
                        PurchaseOrderId = po.Id,
                        DateReceived = DateTime.Now,
                        ReceivedBy = vm.ReceivedBy,
                        Remarks = string.IsNullOrWhiteSpace(vm.Remarks) ? null : vm.Remarks.Trim()
                    };

                    db.DeliveryReceipts.Add(dr);
                    db.SaveChanges();

                    int totalAccepted = 0;
                    var service = new InventoryService(db);

                    foreach (var line in vm.Lines)
                    {
                        db.DeliveryReceiptItems.Add(new DeliveryReceiptItem
                        {
                            DeliveryReceiptId = dr.Id,
                            ItemId = line.ItemId,
                            QuantityDelivered = line.QuantityDelivered,
                            QuantityAccepted = line.QuantityAccepted,
                            QuantityRejected = line.QuantityRejected,
                            Remarks = string.IsNullOrWhiteSpace(line.Remarks) ? null : line.Remarks.Trim()
                        });

                        if (line.QuantityAccepted > 0)
                        {
                            totalAccepted += line.QuantityAccepted;
                            var stockError = service.ReceiveStock(line.ItemId, line.QuantityAccepted);
                            if (stockError != null)
                            {
                                tx.Rollback();
                                TempData["Error"] = stockError;
                                return RedirectToAction("Index");
                            }
                        }
                    }

                    db.SaveChanges();

                    // Allocate accepted stock to Pending requisitions (prioritize linked RepF requisition first)
                    if (totalAccepted > 0)
                    {
                        if (po.ReplenishmentForm != null)
                        {
                            var linkedReq = db.Requisitions.Find(po.ReplenishmentForm.RequisitionId);
                            if (linkedReq != null && linkedReq.Status == "Pending")
                            {
                                service.AllocateToRequisition(linkedReq.Id);
                            }
                        }

                        var otherPendingIds = db.Requisitions
                            .Where(r => r.Status == "Pending")
                            .OrderBy(r => r.DateNeeded)
                            .Select(r => r.Id)
                            .ToList();

                        foreach (var reqId in otherPendingIds)
                        {
                            service.AllocateToRequisition(reqId);
                        }

                        po.Status = "Received";
                        db.SaveChanges();
                    }

                    tx.Commit();

                    TempData["Success"] = totalAccepted > 0
                        ? dr.DrNumber + " recorded. Accepted stock added to inventory and allocated to pending requests."
                        : dr.DrNumber + " recorded with all items rejected. PO remains Ordered for supplier redelivery.";

                    return RedirectToAction("ReceiptDetails", new { id = dr.Id });
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    TempData["Error"] = "Could not record delivery: " + ex.Message;
                    return View(vm);
                }
            }
        }

        // GET: Delivery/ReceiptDetails/5 (Owner & Inventory can view)
        public ActionResult ReceiptDetails(int? id)
        {
            if (id == null)
            {
                return RedirectToAction("Index");
            }

            var dr = db.DeliveryReceipts
                .Include(d => d.PurchaseOrder.Supplier)
                .Include(d => d.PurchaseOrder.ReplenishmentForm)
                .Include(d => d.DeliveryReceiptItems.Select(i => i.Item))
                .FirstOrDefault(d => d.Id == id.Value);

            if (dr == null)
            {
                return HttpNotFound();
            }

            return View(dr);
        }

        // GET: Delivery/Issuances (Owner, Inventory, Mechanic can view; Mechanic sees own slips only)
        [OverrideActionFilters]
        [RequireRole("Owner", "Inventory", "Mechanic")]
        public ActionResult Issuances()
        {
            bool isMechanic = AuthSession.IsRole(Session, "Mechanic");
            var myName = AuthSession.FullName(Session);

            var readyToIssue = new List<Requisition>();
            if (!isMechanic)
            {
                var existingSlipReqIds = db.IssuanceSlips
                    .Select(s => s.RequisitionId)
                    .ToList();

                var approvedCandidates = db.Requisitions
                    .Include(r => r.RequisitionItems.Select(ri => ri.Item))
                    .Where(r => r.Status == "Approved" && !existingSlipReqIds.Contains(r.Id))
                    .OrderBy(r => r.DateNeeded)
                    .ToList();

                readyToIssue = approvedCandidates
                    .Where(r => r.RequisitionItems.Any() && r.RequisitionItems.All(l => l.QuantityReserved >= l.Quantity))
                    .ToList();
            }

            var slipsQuery = db.IssuanceSlips
                .Include(s => s.Requisition)
                .Include(s => s.IssuanceSlipItems.Select(i => i.Item))
                .AsQueryable();

            if (isMechanic)
            {
                slipsQuery = slipsQuery.Where(s => s.IssuedTo == myName);
            }

            var vm = new IssuanceIndexVM
            {
                ReadyRequisitions = readyToIssue,
                IssuanceSlips = slipsQuery.OrderByDescending(s => s.DateIssued).ToList()
            };

            return View(vm);
        }

        // GET: Delivery/CreateIssuance/5 (Inventory ONLY)
        [RequireRole("Inventory")]
        public ActionResult CreateIssuance(int? id)
        {
            if (id == null)
            {
                return RedirectToAction("Issuances");
            }

            var req = db.Requisitions
                .Include(r => r.RequisitionItems.Select(ri => ri.Item))
                .FirstOrDefault(r => r.Id == id.Value);

            if (req == null)
            {
                return HttpNotFound();
            }

            if (req.Status != "Approved" || req.RequisitionItems.Any(l => l.QuantityReserved < l.Quantity))
            {
                TempData["Error"] = "This requisition must be Approved and fully reserved before preparing an Issuance Slip.";
                return RedirectToAction("Issuances");
            }

            var existingSlip = db.IssuanceSlips.FirstOrDefault(s => s.RequisitionId == req.Id);
            if (existingSlip != null)
            {
                return RedirectToAction("IssuanceDetails", new { id = existingSlip.Id });
            }

            ViewBag.Requisition = req;

            var vm = new IssuanceCreateVM
            {
                RequisitionId = req.Id,
                RequesterName = req.RequesterName,
                Purpose = req.Purpose,
                IssuedTo = req.RequesterName,
                IssuedBy = AuthSession.FullName(Session)
            };

            return View(vm);
        }

        // POST: Delivery/CreateIssuance (Inventory ONLY — IssuedBy locked server-side)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Inventory")]
        public ActionResult CreateIssuance(IssuanceCreateVM vm)
        {
            var req = db.Requisitions
                .Include(r => r.RequisitionItems.Select(ri => ri.Item))
                .FirstOrDefault(r => r.Id == vm.RequisitionId);

            if (req == null)
            {
                return HttpNotFound();
            }

            ViewBag.Requisition = req;
            vm.RequesterName = req.RequesterName;
            vm.Purpose = req.Purpose;
            vm.IssuedTo = req.RequesterName;
            vm.IssuedBy = AuthSession.FullName(Session);
            ModelState.Remove("IssuedTo");
            ModelState.Remove("IssuedBy");

            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            if (req.Status != "Approved" || req.RequisitionItems.Any(l => l.QuantityReserved < l.Quantity))
            {
                TempData["Error"] = "Cannot prepare Issuance Slip: items are no longer fully reserved.";
                return RedirectToAction("Issuances");
            }

            if (db.IssuanceSlips.Any(s => s.RequisitionId == req.Id))
            {
                TempData["Error"] = "An Issuance Slip already exists for RF-" + req.Id.ToString("D4") + ".";
                return RedirectToAction("Issuances");
            }

            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    var slip = new IssuanceSlip
                    {
                        IsNumber = GenerateIsNumber(),
                        RequisitionId = req.Id,
                        IssuedTo = vm.IssuedTo,
                        IssuedBy = vm.IssuedBy,
                        DateIssued = DateTime.Now,
                        Status = "Prepared"
                    };

                    db.IssuanceSlips.Add(slip);
                    db.SaveChanges();

                    foreach (var line in req.RequisitionItems)
                    {
                        if (line.Quantity <= 0) continue;
                        db.IssuanceSlipItems.Add(new IssuanceSlipItem
                        {
                            IssuanceSlipId = slip.Id,
                            ItemId = line.ItemId,
                            Quantity = line.Quantity
                        });
                    }

                    db.SaveChanges();
                    tx.Commit();

                    TempData["Success"] = slip.IsNumber + " prepared. Have the requester (" + slip.IssuedTo + ") acknowledge receipt to release stock.";
                    return RedirectToAction("IssuanceDetails", new { id = slip.Id });
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    TempData["Error"] = "Could not create Issuance Slip: " + ex.Message;
                    return View(vm);
                }
            }
        }

        // GET: Delivery/IssuanceDetails/5 (Owner, Inventory, or assigned Mechanic)
        [OverrideActionFilters]
        [RequireRole("Owner", "Inventory", "Mechanic")]
        public ActionResult IssuanceDetails(int? id)
        {
            if (id == null)
            {
                return RedirectToAction("Issuances");
            }

            var slip = db.IssuanceSlips
                .Include(s => s.Requisition)
                .Include(s => s.IssuanceSlipItems.Select(i => i.Item))
                .FirstOrDefault(s => s.Id == id.Value);

            if (slip == null)
            {
                return HttpNotFound();
            }

            // Prevent one mechanic from viewing another mechanic's Issuance Slip via URL
            if (AuthSession.IsRole(Session, "Mechanic") &&
                !string.Equals(slip.IssuedTo, AuthSession.FullName(Session), StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "You can only view your own issuance slips.";
                return RedirectToAction("Issuances");
            }

            return View(slip);
        }

        // POST: Delivery/Acknowledge/5 (Assigned Mechanic ONLY — deducts stock & closes RF + RepF)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [OverrideActionFilters]
        [RequireRole("Mechanic")]
        public ActionResult Acknowledge(int id, string acknowledgedBy)
        {
            var slip = db.IssuanceSlips
                .Include(s => s.Requisition)
                .FirstOrDefault(s => s.Id == id);

            if (slip == null)
            {
                return HttpNotFound();
            }

            var signer = AuthSession.FullName(Session);
            if (!string.Equals(slip.IssuedTo, signer, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Only the assigned requester (" + slip.IssuedTo + ") can acknowledge this Issuance Slip.";
                return RedirectToAction("Issuances");
            }

            if (slip.Status != "Prepared")
            {
                TempData["Error"] = "This Issuance Slip has already been acknowledged.";
                return RedirectToAction("IssuanceDetails", new { id = slip.Id });
            }

            using (var tx = db.Database.BeginTransaction())
            {
                try
                {
                    var service = new InventoryService(db);
                    var error = service.IssueStock(slip.RequisitionId);
                    if (error != null)
                    {
                        tx.Rollback();
                        TempData["Error"] = error;
                        return RedirectToAction("IssuanceDetails", new { id = slip.Id });
                    }

                    slip.AcknowledgedBy = signer;
                    slip.DateAcknowledged = DateTime.Now;
                    slip.Status = "Acknowledged";
                    db.SaveChanges();

                    tx.Commit();

                    TempData["Success"] = slip.IsNumber + " acknowledged by " + slip.AcknowledgedBy + ". Stock deducted and requisition closed.";
                    return RedirectToAction("IssuanceDetails", new { id = slip.Id });
                }
                catch (Exception ex)
                {
                    tx.Rollback();
                    TempData["Error"] = "Could not complete acknowledgment: " + ex.Message;
                    return RedirectToAction("IssuanceDetails", new { id = slip.Id });
                }
            }
        }

        private string GenerateDrNumber()
        {
            int seq = db.DeliveryReceipts.Count() + 1;
            string code = "DR-" + seq.ToString("D4");
            while (db.DeliveryReceipts.Any(d => d.DrNumber == code))
            {
                seq++;
                code = "DR-" + seq.ToString("D4");
            }
            return code;
        }

        private string GenerateIsNumber()
        {
            int seq = db.IssuanceSlips.Count() + 1;
            string code = "IS-" + seq.ToString("D4");
            while (db.IssuanceSlips.Any(s => s.IsNumber == code))
            {
                seq++;
                code = "IS-" + seq.ToString("D4");
            }
            return code;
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