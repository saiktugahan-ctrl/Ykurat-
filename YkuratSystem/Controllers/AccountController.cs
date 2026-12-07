using System;
using System.Linq;
using System.Web.Mvc;
using YkuratSystem.Models;

namespace YkuratSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly YkuratDBEntities1 db = new YkuratDBEntities1();
        private static readonly string[] AllowedRoles = { "Owner", "Mechanic", "Inventory", "Purchasing" };

        // GET: Account/Login
        [HttpGet]
        public ActionResult Login(string returnUrl)
        {
            if (AuthSession.IsLoggedIn(Session))
                return RedirectByRole(AuthSession.Role(Session));

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string username, string password, string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            var cleanUser = (username ?? "").Trim();

            if (string.IsNullOrEmpty(cleanUser) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Please enter both your username and password.";
                return View();
            }

            var user = db.Users.FirstOrDefault(u => u.Username == cleanUser && u.IsActive);
            bool needsUpgrade;
            if (user == null || !PasswordHasher.VerifyPassword(password, user.PasswordHash, out needsUpgrade))
            {
                ViewBag.Error = "Invalid username or password, or your account has been deactivated.";
                return View();
            }

            if (needsUpgrade)
            {
                user.PasswordHash = PasswordHasher.HashPassword(password);
                db.SaveChanges();
            }

            Session["UserId"] = user.Id;
            Session["Username"] = user.Username;
            Session["FullName"] = user.FullName;
            Session["Role"] = user.Role;

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectByRole(user.Role);
        }

        // POST: Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login", "Account");
        }

        // GET: Account/Users (Owner only)
        [RequireRole("Owner")]
        public ActionResult Users()
        {
            var list = db.Users
                .OrderByDescending(u => u.IsActive)
                .ThenBy(u => u.Role)
                .ThenBy(u => u.FullName)
                .ToList();
            return View(list);
        }

        // POST: Account/CreateUser (Owner only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Owner")]
        public ActionResult CreateUser(string fullName, string username, string password, string role)
        {
            var cleanName = (fullName ?? "").Trim();
            var cleanUser = (username ?? "").Trim().ToLowerInvariant();
            var cleanRole = (role ?? "").Trim();

            if (string.IsNullOrEmpty(cleanName) || string.IsNullOrEmpty(cleanUser) || string.IsNullOrEmpty(password))
            {
                TempData["Error"] = "Full name, username, and password are required.";
                return RedirectToAction("Users");
            }

            if (password.Length < 6)
            {
                TempData["Error"] = "Password must be at least 6 characters.";
                return RedirectToAction("Users");
            }

            if (!AllowedRoles.Contains(cleanRole))
            {
                TempData["Error"] = "Invalid role selected.";
                return RedirectToAction("Users");
            }

            if (db.Users.Any(u => u.Username == cleanUser))
            {
                TempData["Error"] = "Username '" + cleanUser + "' already exists.";
                return RedirectToAction("Users");
            }

            db.Users.Add(new User
            {
                FullName = cleanName,
                Username = cleanUser,
                PasswordHash = PasswordHasher.HashPassword(password),
                Role = cleanRole,
                IsActive = true,
                DateCreated = DateTime.Now
            });
            db.SaveChanges();

            TempData["Success"] = "Account created for " + cleanName + " (" + cleanRole + ").";
            return RedirectToAction("Users");
        }

        // POST: Account/ToggleActive/5 (Owner only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Owner")]
        public ActionResult ToggleActive(int id)
        {
            if (id == AuthSession.UserId(Session))
            {
                TempData["Error"] = "You cannot deactivate your own active Owner account.";
                return RedirectToAction("Users");
            }

            var user = db.Users.Find(id);
            if (user == null) return HttpNotFound();

            user.IsActive = !user.IsActive;
            db.SaveChanges();

            TempData["Success"] = user.FullName + " is now " + (user.IsActive ? "Active" : "Deactivated") + ".";
            return RedirectToAction("Users");
        }   

        private ActionResult RedirectByRole(string role)
        {
            if (string.Equals(role, "Mechanic", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Index", "Requisitions");
            if (string.Equals(role, "Inventory", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Index", "Inventory");
            if (string.Equals(role, "Purchasing", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Index", "Purchasing");
            return RedirectToAction("Index", "Home");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}