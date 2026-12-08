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
    [RequireRole("Owner", "Mechanic")]
    public class RequisitionsController : Controller
    {
        private YkuratDBEntities1 db = new YkuratDBEntities1();

        // GET: Requisitions
        public ActionResult Index()
        {
            var query = db.Requisitions.AsQueryable();

            // Mechanics see their own requisitions; Owner sees all
            if (AuthSession.IsRole(Session, "Mechanic"))
            {
                var myName = AuthSession.FullName(Session);
                query = query.Where(r => r.RequesterName == myName);
            }

            return View(query.OrderByDescending(r => r.DateRequested).ToList());
        }

        // GET: Requisitions/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return RedirectToAction("Index");
            }

            Requisition requisition = db.Requisitions.Find(id);
            if (requisition == null)
            {
                return HttpNotFound();
            }

            // Prevent one mechanic from opening another mechanic's RF via URL
            if (AuthSession.IsRole(Session, "Mechanic") &&
                !string.Equals(requisition.RequesterName, AuthSession.FullName(Session), StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "You can only view your own requisition forms.";
                return RedirectToAction("Index");
            }

            return View(requisition);
        }

        // GET: Requisitions/Create (Mechanic only)
        [RequireRole("Mechanic")]
        public ActionResult Create()
        {
            ViewBag.Items = db.Items.OrderBy(i => i.Name).ToList();
            var model = new RequisitionFormVM
            {
                RequesterName = AuthSession.FullName(Session),
                DateNeeded = DateTime.Today.AddDays(1),
                Lines = new List<RequisitionLineVM> { new RequisitionLineVM { Quantity = 1 } }
            };
            return View(model);
        }

        // POST: Requisitions/Create (Mechanic only — RequesterName locked server-side)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Mechanic")]
        public ActionResult Create(RequisitionFormVM model)
        {
            var verifiedName = AuthSession.FullName(Session);
            model.RequesterName = verifiedName;
            ModelState.Remove("RequesterName");

            var lines = (model.Lines ?? new List<RequisitionLineVM>())
                        .Where(l => l.ItemId > 0 && l.Quantity > 0).ToList();

            if (lines.Count == 0)
                ModelState.AddModelError("", "Please add at least one item with a quantity.");

            if (model.DateNeeded.Date < DateTime.Today)
                ModelState.AddModelError("DateNeeded", "The date needed cannot be in the past.");

            if (ModelState.IsValid)
            {
                var req = new Requisition
                {
                    RequesterName = verifiedName,
                    Purpose = model.Purpose,
                    DateRequested = DateTime.Now,
                    DateNeeded = model.DateNeeded,
                    Status = "Submitted"
                };

                foreach (var l in lines)
                {
                    req.RequisitionItems.Add(new RequisitionItem
                    {
                        ItemId = l.ItemId,
                        Quantity = l.Quantity,
                        QuantityReserved = 0
                    });
                }

                db.Requisitions.Add(req);
                db.SaveChanges();
                TempData["Success"] = "Requisition RF-" + req.Id.ToString("D4") + " submitted for Owner approval.";
                return RedirectToAction("Index");
            }

            ViewBag.Items = db.Items.OrderBy(i => i.Name).ToList();
            return View(model);
        }

        // POST: Requisitions/Approve/5 (Owner ONLY)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Owner")]
        public ActionResult Approve(int id)
        {
            var req = db.Requisitions.Find(id);
            if (req == null) return HttpNotFound();

            if (req.Status == "Submitted")
            {
                req.Status = "Approved";
                req.RejectReason = null;
                db.SaveChanges();
                TempData["Success"] = "Requisition RF-" + req.Id.ToString("D4") + " approved.";
            }
            return RedirectToAction("Details", new { id = id });
        }

        // POST: Requisitions/Reject/5 (Owner ONLY)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Owner")]
        public ActionResult Reject(int id, string reason)
        {
            var req = db.Requisitions.Find(id);
            if (req == null) return HttpNotFound();

            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Please write a reason for returning this requisition.";
                return RedirectToAction("Details", new { id = id });
            }

            if (req.Status == "Submitted")
            {
                req.Status = "Returned";
                req.RejectReason = reason.Trim();
                db.SaveChanges();
                TempData["Success"] = "Requisition RF-" + req.Id.ToString("D4") + " returned for revision.";
            }
            return RedirectToAction("Details", new { id = id });
        }

        // POST: Requisitions/Cancel/5 (Mechanic only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Mechanic")]
        public ActionResult Cancel(int id)
        {
            var req = db.Requisitions.Find(id);
            if (req == null) return HttpNotFound();

            if (req.Status == "Returned" && req.RequesterName == AuthSession.FullName(Session))
            {
                req.Status = "Cancelled";
                db.SaveChanges();
                TempData["Success"] = "Requisition RF-" + req.Id.ToString("D4") + " cancelled.";
            }
            return RedirectToAction("Details", new { id = id });
        }

        // GET: Requisitions/Revise/5 (Mechanic only)
        [RequireRole("Mechanic")]
        public ActionResult Revise(int? id)
        {
            if (id == null) return RedirectToAction("Index");
            var req = db.Requisitions.Find(id);
            if (req == null) return HttpNotFound();

            if (req.Status != "Returned" || req.RequesterName != AuthSession.FullName(Session))
                return RedirectToAction("Details", new { id = id });

            var model = new RequisitionFormVM
            {
                RequesterName = req.RequesterName,
                Purpose = req.Purpose,
                DateNeeded = req.DateNeeded,
                Lines = req.RequisitionItems
                           .Select(x => new RequisitionLineVM { ItemId = x.ItemId, Quantity = x.Quantity })
                           .ToList()
            };

            ViewBag.Items = db.Items.OrderBy(i => i.Name).ToList();
            ViewBag.RequisitionId = req.Id;
            ViewBag.RejectReason = req.RejectReason;
            return View(model);
        }

        // POST: Requisitions/Revise/5 (Mechanic only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Mechanic")]
        public ActionResult Revise(int id, RequisitionFormVM model)
        {
            var req = db.Requisitions.Find(id);
            if (req == null) return HttpNotFound();

            if (req.Status != "Returned" || req.RequesterName != AuthSession.FullName(Session))
                return RedirectToAction("Details", new { id = id });

            model.RequesterName = req.RequesterName;
            ModelState.Remove("RequesterName");

            var lines = (model.Lines ?? new List<RequisitionLineVM>())
                        .Where(l => l.ItemId > 0 && l.Quantity > 0).ToList();

            if (lines.Count == 0)
                ModelState.AddModelError("", "Please add at least one item with a quantity.");

            if (model.DateNeeded.Date < DateTime.Today)
                ModelState.AddModelError("DateNeeded", "The date needed cannot be in the past.");

            if (ModelState.IsValid)
            {
                req.Purpose = model.Purpose;
                req.DateNeeded = model.DateNeeded;

                db.RequisitionItems.RemoveRange(req.RequisitionItems.ToList());
                foreach (var l in lines)
                {
                    req.RequisitionItems.Add(new RequisitionItem
                    {
                        ItemId = l.ItemId,
                        Quantity = l.Quantity,
                        QuantityReserved = 0
                    });
                }

                req.Status = "Submitted";
                req.RejectReason = null;

                db.SaveChanges();
                TempData["Success"] = "Requisition RF-" + req.Id.ToString("D4") + " revised and resubmitted.";
                return RedirectToAction("Details", new { id = id });
            }

            ViewBag.Items = db.Items.OrderBy(i => i.Name).ToList();
            ViewBag.RequisitionId = id;
            ViewBag.RejectReason = req.RejectReason;
            return View(model);
        }

        // GET: Requisitions/Edit/5 (Owner only)
        [RequireRole("Owner")]
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return RedirectToAction("Index");
            }
            Requisition requisition = db.Requisitions.Find(id);
            if (requisition == null)
            {
                return HttpNotFound();
            }
            return View(requisition);
        }

        // POST: Requisitions/Edit/5 (Owner only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Owner")]
        public ActionResult Edit([Bind(Include = "Id,RequesterName,Purpose,DateRequested,DateNeeded,Status,RejectReason")] Requisition requisition)
        {
            if (ModelState.IsValid)
            {
                db.Entry(requisition).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(requisition);
        }

        // GET: Requisitions/Delete/5 (Owner only)
        [RequireRole("Owner")]
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return RedirectToAction("Index");
            }
            Requisition requisition = db.Requisitions.Find(id);
            if (requisition == null)
            {
                return HttpNotFound();
            }
            return View(requisition);
        }

        // POST: Requisitions/Delete/5 (Owner only)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [RequireRole("Owner")]
        public ActionResult DeleteConfirmed(int id)
        {
            Requisition requisition = db.Requisitions.Find(id);
            if (requisition != null)
            {
                db.Requisitions.Remove(requisition);
                db.SaveChanges();
            }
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