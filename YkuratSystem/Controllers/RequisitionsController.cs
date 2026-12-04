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
    public class RequisitionsController : Controller
    {
        private YkuratDBEntities1 db = new YkuratDBEntities1();

        // GET: Requisitions
        public ActionResult Index()
        {
            return View(db.Requisitions.OrderByDescending(r => r.DateRequested).ToList());
        }

        // GET: Requisitions/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Requisition requisition = db.Requisitions.Find(id);
            if (requisition == null)
            {
                return HttpNotFound();
            }
            return View(requisition);
        }

        // GET: Requisitions/Create
        public ActionResult Create()
        {
            ViewBag.Items = db.Items.OrderBy(i => i.Name).ToList();
            var model = new RequisitionFormVM
            {
                DateNeeded = DateTime.Today.AddDays(1),
                Lines = new List<RequisitionLineVM> { new RequisitionLineVM { Quantity = 1 } }
            };
            return View(model);
        }

        // POST: Requisitions/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(RequisitionFormVM model)
        {
            // keep only the lines that have an item and a quantity above 0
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
                    RequesterName = model.RequesterName,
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
                return RedirectToAction("Index");
            }

            ViewBag.Items = db.Items.OrderBy(i => i.Name).ToList();
            return View(model);
        }

        // POST: Requisitions/Approve/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Approve(int id)
        {
            var req = db.Requisitions.Find(id);
            if (req == null) return HttpNotFound();

            // only a Submitted request can be approved
            if (req.Status == "Submitted")
            {
                req.Status = "Approved";
                req.RejectReason = null;
                db.SaveChanges();
            }
            return RedirectToAction("Details", new { id = id });
        }

        // POST: Requisitions/Reject/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reject(int id, string reason)
        {
            var req = db.Requisitions.Find(id);
            if (req == null) return HttpNotFound();

            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["Error"] = "Please write a reason for rejecting.";
                return RedirectToAction("Details", new { id = id });
            }

            // only a Submitted request can be rejected
            if (req.Status == "Submitted")
            {
                req.Status = "Returned";
                req.RejectReason = reason;
                db.SaveChanges();
            }
            return RedirectToAction("Details", new { id = id });
        }
        // POST: Requisitions/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(int id)
        {
            var req = db.Requisitions.Find(id);
            if (req == null) return HttpNotFound();

            // only a Returned request can be cancelled
            if (req.Status == "Returned")
            {
                req.Status = "Cancelled";
                db.SaveChanges();
            }
            return RedirectToAction("Details", new { id = id });
        }

        // GET: Requisitions/Revise/5
        public ActionResult Revise(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var req = db.Requisitions.Find(id);
            if (req == null) return HttpNotFound();

            // only a Returned request can be revised
            if (req.Status != "Returned")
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

        // POST: Requisitions/Revise/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Revise(int id, RequisitionFormVM model)
        {
            var req = db.Requisitions.Find(id);
            if (req == null) return HttpNotFound();

            if (req.Status != "Returned")
                return RedirectToAction("Details", new { id = id });

            var lines = (model.Lines ?? new List<RequisitionLineVM>())
                        .Where(l => l.ItemId > 0 && l.Quantity > 0).ToList();

            if (lines.Count == 0)
                ModelState.AddModelError("", "Please add at least one item with a quantity.");

            if (model.DateNeeded.Date < DateTime.Today)
                ModelState.AddModelError("DateNeeded", "The date needed cannot be in the past.");

            if (ModelState.IsValid)
            {
                req.RequesterName = model.RequesterName;
                req.Purpose = model.Purpose;
                req.DateNeeded = model.DateNeeded;

                // replace the old item lines with the new ones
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

                // back to the owner for a new decision
                req.Status = "Submitted";
                req.RejectReason = null;

                db.SaveChanges();
                return RedirectToAction("Details", new { id = id });
            }

            ViewBag.Items = db.Items.OrderBy(i => i.Name).ToList();
            ViewBag.RequisitionId = id;
            ViewBag.RejectReason = req.RejectReason;
            return View(model);
        }

        // GET: Requisitions/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Requisition requisition = db.Requisitions.Find(id);
            if (requisition == null)
            {
                return HttpNotFound();
            }
            return View(requisition);
        }

        // POST: Requisitions/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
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

        // GET: Requisitions/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Requisition requisition = db.Requisitions.Find(id);
            if (requisition == null)
            {
                return HttpNotFound();
            }
            return View(requisition);
        }

        // POST: Requisitions/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Requisition requisition = db.Requisitions.Find(id);
            db.Requisitions.Remove(requisition);
            db.SaveChanges();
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