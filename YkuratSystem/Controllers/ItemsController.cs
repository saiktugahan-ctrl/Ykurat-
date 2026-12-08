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
    public class ItemsController : Controller
    {
        private YkuratDBEntities1 db = new YkuratDBEntities1();

        // GET: Items (Owner & Inventory can view)
        public ActionResult Index()
        {
            var items = db.Items.OrderBy(i => i.Name).ToList();
            return View(items);
        }

        // GET: Items/Create (Inventory ONLY)
        [RequireRole("Inventory")]
        public ActionResult Create()
        {
            ViewBag.ItemNames = db.Items.Select(i => i.Name).Distinct().OrderBy(n => n).ToList();
            return View();
        }

        // POST: Items/Create (Inventory ONLY)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Inventory")]
        public ActionResult Create([Bind(Include = "Name,Type,QuantityOnHand,MinimumLevel")] Item item)
        {
            if (ModelState.IsValid)
            {
                item.QuantityReserved = 0;   // a new item has nothing reserved
                db.Items.Add(item);
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.ItemNames = db.Items.Select(i => i.Name).Distinct().OrderBy(n => n).ToList();
            return View(item);
        }

        // GET: Items/Edit/5 (Inventory ONLY)
        [RequireRole("Inventory")]
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return RedirectToAction("Index");
            }
            Item item = db.Items.Find(id);
            if (item == null)
            {
                return HttpNotFound();
            }
            return View(item);
        }

        // POST: Items/Edit/5 (Inventory ONLY)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Inventory")]
        public ActionResult Edit(int id, string name, string type, int quantityOnHand, int minimumLevel)
        {
            var item = db.Items.Find(id);
            if (item == null)
            {
                return HttpNotFound();
            }

            if (quantityOnHand < item.QuantityReserved)
            {
                ModelState.AddModelError("", "On Hand cannot be lower than the Reserved quantity (" + item.QuantityReserved + ").");
            }
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(type))
            {
                ModelState.AddModelError("", "Name and Type are required.");
            }

            if (ModelState.IsValid)
            {
                item.Name = name;
                item.Type = type;
                item.QuantityOnHand = quantityOnHand;
                item.MinimumLevel = minimumLevel;
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return View(item);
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