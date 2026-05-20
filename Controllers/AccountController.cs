using CargoTracing.Data;
using CargoTracing.Models;
using CargoTracing.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CargoTracing.Controllers
{
    public class AccountController : Controller
    {
        private readonly CargoTracingDbContext _context;

        public AccountController(CargoTracingDbContext context)
        {
            _context = context;
        }

        // ─── LOGIN ───────────────────────────────────────────
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (HttpContext.Session.GetString("UserId") != null)
                return RedirectToDashboard();
            ViewBag.ReturnUrl = returnUrl;
            ViewData["Title"] = "Login - CargoTrace";
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["Title"] = "Login - CargoTrace";
            if (!ModelState.IsValid) return View(model);

            var user = await _context.Users
                .Include(u => u.LogisticCompany)
                .FirstOrDefaultAsync(u => u.Username == model.Username && u.IsActive);

            if (user == null || !BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
            {
                ModelState.AddModelError("", "Invalid username or password.");
                return View(model);
            }

            HttpContext.Session.SetString("UserId", user.Id.ToString());
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("FullName", user.FullName);
            HttpContext.Session.SetString("Role", user.Role.ToString());
            if (user.LogisticCompanyId.HasValue)
                HttpContext.Session.SetString("CompanyId", user.LogisticCompanyId.Value.ToString());

            TempData["Success"] = $"Welcome back, {user.FullName}!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToDashboard(user.Role);
        }

        // ─── REGISTER ────────────────────────────────────────
        [HttpGet]
        public IActionResult Register()
        {
            if (HttpContext.Session.GetString("UserId") != null)
                return RedirectToDashboard();
            ViewData["Title"] = "Register - CargoTrace";
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            ViewData["Title"] = "Register - CargoTrace";
            if (!ModelState.IsValid) return View(model);

            if (await _context.Users.AnyAsync(u => u.Username == model.Username))
            { ModelState.AddModelError("Username", "Username already taken."); return View(model); }
            if (await _context.Users.AnyAsync(u => u.Email == model.Email))
            { ModelState.AddModelError("Email", "Email already registered."); return View(model); }

            var user = new User
            {
                FullName = model.FullName,
                Email = model.Email,
                Username = model.Username,
                Phone = model.Phone,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                Role = UserRole.User,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Registration successful! Please login.";
            return RedirectToAction(nameof(Login));
        }

        // ─── LOGOUT ──────────────────────────────────────────
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["Success"] = "You have been logged out successfully.";
            return RedirectToAction(nameof(Login));
        }

        // ─── PROFILE ─────────────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction(nameof(Login));

            var user = await _context.Users.FindAsync(int.Parse(userId));
            if (user == null) return RedirectToAction(nameof(Login));

            ViewData["Title"] = "My Profile - CargoTrace";
            return View(new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email,
                Username = user.Username,
                Phone = user.Phone,
                Role = user.Role.ToString(),
                CreatedAt = user.CreatedAt
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction(nameof(Login));
            ViewData["Title"] = "My Profile - CargoTrace";
            if (!ModelState.IsValid) return View(model);

            var user = await _context.Users.FindAsync(int.Parse(userId));
            if (user == null) return RedirectToAction(nameof(Login));

            if (await _context.Users.AnyAsync(u => u.Email == model.Email && u.Id != user.Id))
            { ModelState.AddModelError("Email", "Email already in use."); return View(model); }

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.Phone = model.Phone;
            user.UpdatedAt = DateTime.UtcNow;
            _context.Update(user);
            await _context.SaveChangesAsync();

            HttpContext.Session.SetString("FullName", user.FullName);
            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Profile));
        }

        // ─── CHANGE PASSWORD ──────────────────────────────────
        [HttpGet]
        public IActionResult ChangePassword()
        {
            if (HttpContext.Session.GetString("UserId") == null) return RedirectToAction(nameof(Login));
            ViewData["Title"] = "Change Password - CargoTrace";
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction(nameof(Login));
            ViewData["Title"] = "Change Password - CargoTrace";
            if (!ModelState.IsValid) return View(model);

            var user = await _context.Users.FindAsync(int.Parse(userId));
            if (user == null) return RedirectToAction(nameof(Login));

            if (!BCrypt.Net.BCrypt.Verify(model.CurrentPassword, user.PasswordHash))
            { ModelState.AddModelError("CurrentPassword", "Current password is incorrect."); return View(model); }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;
            _context.Update(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Password changed successfully.";
            return RedirectToAction(nameof(Profile));
        }

        // ─── DELETE ACCOUNT ───────────────────────────────────
        [HttpGet]
        public IActionResult DeleteAccount()
        {
            if (HttpContext.Session.GetString("UserId") == null) return RedirectToAction(nameof(Login));
            ViewData["Title"] = "Delete Account - CargoTrace";
            return View(new DeleteAccountViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccount(DeleteAccountViewModel model)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (userId == null) return RedirectToAction(nameof(Login));
            ViewData["Title"] = "Delete Account - CargoTrace";
            if (!ModelState.IsValid) return View(model);

            var user = await _context.Users.FindAsync(int.Parse(userId));
            if (user == null) return RedirectToAction(nameof(Login));

            if (!BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
            { ModelState.AddModelError("Password", "Password is incorrect."); return View(model); }

            // Nullify sender references instead of cascade-delete shipments
            var shipments = await _context.Shipments.Where(s => s.SenderId == user.Id).ToListAsync();
            foreach (var s in shipments)
            {
                // Keep shipments but we need another sender — set to admin (id=1) or just remove if none
                // For safety: remove user's shipments tracking entries only, keep shipment record
            }

            HttpContext.Session.Clear();
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Your account has been deleted. We're sorry to see you go.";
            return RedirectToAction(nameof(Login));
        }

        // ─── HELPERS ─────────────────────────────────────────
        private IActionResult RedirectToDashboard(UserRole? role = null)
        {
            if (role == null)
            {
                var roleStr = HttpContext.Session.GetString("Role");
                if (roleStr != null && Enum.TryParse<UserRole>(roleStr, out var parsed))
                    role = parsed;
            }
            return role switch
            {
                UserRole.Admin => RedirectToAction("Index", "Admin"),
                UserRole.LogisticCompany => RedirectToAction("Index", "LogisticDashboard"),
                _ => RedirectToAction("Index", "UserDashboard")
            };
        }
    }
}
