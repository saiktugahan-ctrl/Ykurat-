using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace YkuratSystem.Models
{
    public static class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 100000;

        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Password cannot be empty.");

            byte[] salt = new byte[SaltSize];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
            }

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations))
            {
                byte[] key = pbkdf2.GetBytes(KeySize);
                return "PBKDF2$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(key);
            }
        }

        public static bool VerifyPassword(string password, string storedHash, out bool needsUpgrade)
        {
            needsUpgrade = false;
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHash))
                return false;

            if (storedHash.StartsWith("PBKDF2$", StringComparison.Ordinal))
            {
                var parts = storedHash.Split('$');
                if (parts.Length != 3) return false;

                byte[] salt = Convert.FromBase64String(parts[1]);
                byte[] expectedKey = Convert.FromBase64String(parts[2]);

                using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations))
                {
                    byte[] actualKey = pbkdf2.GetBytes(expectedKey.Length);
                    return ConstantTimeEquals(actualKey, expectedKey);
                }
            }

            if (storedHash.StartsWith("SHA256$", StringComparison.Ordinal))
            {
                string expectedHex = storedHash.Substring("SHA256$".Length);
                using (var sha = SHA256.Create())
                {
                    byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                    var sb = new StringBuilder(bytes.Length * 2);
                    foreach (byte b in bytes)
                        sb.Append(b.ToString("X2"));

                    bool match = ConstantTimeEquals(
                        Encoding.ASCII.GetBytes(sb.ToString()),
                        Encoding.ASCII.GetBytes(expectedHex.ToUpperInvariant())
                    );
                    if (match) needsUpgrade = true;
                    return match;
                }
            }

            return false;
        }

        private static bool ConstantTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }
    }

    public static class AuthSession
    {
        public static bool IsLoggedIn(HttpSessionStateBase session)
        {
            return session != null && session["UserId"] != null;
        }

        public static int UserId(HttpSessionStateBase session)
        {
            return session != null && session["UserId"] != null ? Convert.ToInt32(session["UserId"]) : 0;
        }

        public static string FullName(HttpSessionStateBase session)
        {
            return session != null && session["FullName"] != null ? session["FullName"].ToString() : "";
        }

        public static string Role(HttpSessionStateBase session)
        {
            return session != null && session["Role"] != null ? session["Role"].ToString() : "";
        }

        public static bool IsRole(HttpSessionStateBase session, params string[] roles)
        {
            var current = Role(session);
            return roles != null && roles.Any(r => string.Equals(r, current, StringComparison.OrdinalIgnoreCase));
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class RequireRoleAttribute : ActionFilterAttribute
    {
        private readonly string[] _roles;

        public RequireRoleAttribute(params string[] roles)
        {
            _roles = roles ?? new string[0];
        }

        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            var session = filterContext.HttpContext.Session;
            if (!AuthSession.IsLoggedIn(session))
            {
                string returnUrl = filterContext.HttpContext.Request.RawUrl;
                filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new
                {
                    controller = "Account",
                    action = "Login",
                    returnUrl = returnUrl
                }));
                return;
            }

            if (_roles.Length > 0 && !AuthSession.IsRole(session, _roles))
            {
                filterContext.Controller.TempData["Error"] =
                    "Access denied. Your role (" + AuthSession.Role(session) + ") does not have permission for that page.";
                filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new
                {
                    controller = "Home",
                    action = "Index"
                }));
                return;
            }

            base.OnActionExecuting(filterContext);
        }
    }
}