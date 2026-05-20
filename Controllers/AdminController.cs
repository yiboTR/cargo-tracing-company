using CargoTracing.Data;
using CargoTracing.Filters;
using CargoTracing.Models;
using CargoTracing.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Route = CargoTracing.Models.Route;

namespace CargoTracing.Controllers
{
    [AdminOnly]
    public class AdminController : Controller
    {
        private readonly CargoTracingDbContext _context;

        public AdminController(CargoTracingDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Admin Dashboard - CargoTrace";

            // SQLite: load prices to memory first, then sum (SQLite cannot aggregate decimal in EF)
            var paidPrices = await _context.Shipments
                .Where(s => s.PaymentStatus == PaymentStatus.Paid)
                .Select(s => s.Price)
                .ToListAsync();

            var vm = new AdminDashboardViewModel
            {
                TotalUsers = await _context.Users.CountAsync(),
                TotalShipments = await _context.Shipments.CountAsync(),
                TotalCompanies = await _context.LogisticCompanies.CountAsync(),
                PendingShipments = await _context.Shipments.CountAsync(s => s.Status == ShipmentStatus.Pending),
                InTransitShipments = await _context.Shipments.CountAsync(s => s.Status == ShipmentStatus.InTransit),
                DeliveredShipments = await _context.Shipments.CountAsync(s => s.Status == ShipmentStatus.Delivered),
                TotalRevenue = paidPrices.Sum(),
                RecentShipments = await _context.Shipments
                    .Include(s => s.Sender)
                    .Include(s => s.LogisticCompany)
                    .OrderByDescending(s => s.CreatedAt)
                    .Take(10)
                    .Select(s => new ShipmentListViewModel
                    {
                        Id = s.Id,
                        TrackingNumber = s.TrackingNumber,
                        SenderName = s.Sender.FullName,
                        ReceiverName = s.ReceiverName,
                        OriginCity = s.OriginCity,
                        DestinationCity = s.DestinationCity,
                        Status = s.Status,
                        PaymentStatus = s.PaymentStatus,
                        Price = s.Price,
                        Weight = s.Weight,
                        CompanyName = s.LogisticCompany.CompanyName,
                        CreatedAt = s.CreatedAt,
                        EstimatedDelivery = s.EstimatedDelivery
                    })
                    .ToListAsync()
            };

            ViewBag.ActiveMenu = "dashboard";
            return View(vm);
        }

        // ===== USER MANAGEMENT =====
        public async Task<IActionResult> Users(string? search, string? role, int page = 1)
        {
            ViewData["Title"] = "User Management - CargoTrace";
            int pageSize = 10;

            var query = _context.Users.Include(u => u.LogisticCompany).AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(u => u.FullName.Contains(search) || u.Username.Contains(search) || u.Email.Contains(search));

            if (!string.IsNullOrEmpty(role) && Enum.TryParse<UserRole>(role, out var roleEnum))
                query = query.Where(u => u.Role == roleEnum);

            var total = await query.CountAsync();
            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new UserListViewModel
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    Username = u.Username,
                    Phone = u.Phone,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    CompanyName = u.LogisticCompany != null ? u.LogisticCompany.CompanyName : null,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.Role = role;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)total / pageSize);
            ViewBag.TotalCount = total;
            ViewBag.ActiveMenu = "users";

            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> CreateUser()
        {
            ViewData["Title"] = "Create User - CargoTrace";
            var vm = new UserCreateViewModel
            {
                AvailableCompanies = await _context.LogisticCompanies.Where(c => c.IsActive).ToListAsync()
            };
            ViewBag.ActiveMenu = "users";
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(UserCreateViewModel model)
        {
            ViewData["Title"] = "Create User - CargoTrace";
            model.AvailableCompanies = await _context.LogisticCompanies.Where(c => c.IsActive).ToListAsync();

            if (!ModelState.IsValid)
                return View(model);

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
                Role = model.Role,
                LogisticCompanyId = model.Role == UserRole.LogisticCompany ? model.LogisticCompanyId : null,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"User '{user.Username}' created successfully.";
            return RedirectToAction(nameof(Users));
        }

        [HttpGet]
        public async Task<IActionResult> EditUser(int id)
        {
            ViewData["Title"] = "Edit User - CargoTrace";
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            var vm = new UserEditViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Username = user.Username,
                Phone = user.Phone,
                Role = user.Role,
                LogisticCompanyId = user.LogisticCompanyId,
                IsActive = user.IsActive,
                AvailableCompanies = await _context.LogisticCompanies.Where(c => c.IsActive).ToListAsync()
            };
            ViewBag.ActiveMenu = "users";
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(UserEditViewModel model)
        {
            ViewData["Title"] = "Edit User - CargoTrace";
            model.AvailableCompanies = await _context.LogisticCompanies.Where(c => c.IsActive).ToListAsync();

            if (!ModelState.IsValid)
                return View(model);

            var user = await _context.Users.FindAsync(model.Id);
            if (user == null) return NotFound();

            if (await _context.Users.AnyAsync(u => u.Username == model.Username && u.Id != model.Id))
            { ModelState.AddModelError("Username", "Username already taken."); return View(model); }

            if (await _context.Users.AnyAsync(u => u.Email == model.Email && u.Id != model.Id))
            { ModelState.AddModelError("Email", "Email already in use."); return View(model); }

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.Username = model.Username;
            user.Phone = model.Phone;
            user.Role = model.Role;
            user.LogisticCompanyId = model.Role == UserRole.LogisticCompany ? model.LogisticCompanyId : null;
            user.IsActive = model.IsActive;
            user.UpdatedAt = DateTime.UtcNow;

            _context.Update(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"User '{user.Username}' updated successfully.";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var currentUserId = int.Parse(HttpContext.Session.GetString("UserId")!);
            if (id == currentUserId)
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Users));
            }

            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Users));
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"User '{user.Username}' deleted successfully.";
            return RedirectToAction(nameof(Users));
        }

        // ===== COMPANY MANAGEMENT =====
        public async Task<IActionResult> Companies()
        {
            ViewData["Title"] = "Logistic Companies - CargoTrace";
            var companies = await _context.LogisticCompanies
                .Include(c => c.Employees)
                .Include(c => c.Shipments)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
            ViewBag.ActiveMenu = "companies";
            return View(companies);
        }

        [HttpGet]
        public IActionResult CreateCompany()
        {
            ViewData["Title"] = "Create Company - CargoTrace";
            ViewBag.ActiveMenu = "companies";
            return View(new CompanyCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCompany(CompanyCreateViewModel model)
        {
            ViewData["Title"] = "Create Company - CargoTrace";
            if (!ModelState.IsValid)
                return View(model);

            var company = new LogisticCompany
            {
                CompanyName = model.CompanyName,
                TaxNumber = model.TaxNumber,
                Address = model.Address,
                City = model.City,
                Phone = model.Phone,
                Email = model.Email,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.LogisticCompanies.Add(company);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Company '{company.CompanyName}' created successfully.";
            return RedirectToAction(nameof(Companies));
        }

        [HttpGet]
        public async Task<IActionResult> EditCompany(int id)
        {
            ViewData["Title"] = "Edit Company - CargoTrace";
            var company = await _context.LogisticCompanies.FindAsync(id);
            if (company == null) return NotFound();

            var vm = new CompanyCreateViewModel
            {
                CompanyName = company.CompanyName,
                TaxNumber = company.TaxNumber,
                Address = company.Address,
                City = company.City,
                Phone = company.Phone,
                Email = company.Email,
                IsActive = company.IsActive
            };
            ViewBag.CompanyId = id;
            ViewBag.ActiveMenu = "companies";
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCompany(int id, CompanyCreateViewModel model)
        {
            ViewData["Title"] = "Edit Company - CargoTrace";
            if (!ModelState.IsValid)
            {
                ViewBag.CompanyId = id;
                return View(model);
            }

            var company = await _context.LogisticCompanies.FindAsync(id);
            if (company == null) return NotFound();

            company.CompanyName = model.CompanyName;
            company.TaxNumber = model.TaxNumber;
            company.Address = model.Address;
            company.City = model.City;
            company.Phone = model.Phone;
            company.Email = model.Email;
            company.IsActive = model.IsActive;
            company.UpdatedAt = DateTime.UtcNow;

            _context.Update(company);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Company '{company.CompanyName}' updated successfully.";
            return RedirectToAction(nameof(Companies));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCompany(int id)
        {
            var company = await _context.LogisticCompanies
                .Include(c => c.Shipments)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (company == null) return NotFound();

            if (company.Shipments.Any())
            {
                TempData["Error"] = "Cannot delete company with existing shipments.";
                return RedirectToAction(nameof(Companies));
            }

            _context.LogisticCompanies.Remove(company);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Company '{company.CompanyName}' deleted successfully.";
            return RedirectToAction(nameof(Companies));
        }

        // ===== SHIPMENTS =====
        public async Task<IActionResult> Shipments(string? search, string? status, int page = 1)
        {
            ViewData["Title"] = "All Shipments - CargoTrace";
            int pageSize = 10;

            var query = _context.Shipments
                .Include(s => s.Sender)
                .Include(s => s.LogisticCompany)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(s => s.TrackingNumber.Contains(search) || s.ReceiverName.Contains(search) || s.Sender.FullName.Contains(search));

            if (!string.IsNullOrEmpty(status) && Enum.TryParse<ShipmentStatus>(status, out var statusEnum))
                query = query.Where(s => s.Status == statusEnum);

            var total = await query.CountAsync();
            var shipments = await query
                .OrderByDescending(s => s.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new ShipmentListViewModel
                {
                    Id = s.Id,
                    TrackingNumber = s.TrackingNumber,
                    SenderName = s.Sender.FullName,
                    ReceiverName = s.ReceiverName,
                    OriginCity = s.OriginCity,
                    DestinationCity = s.DestinationCity,
                    Status = s.Status,
                    PaymentStatus = s.PaymentStatus,
                    Price = s.Price,
                    Weight = s.Weight,
                    CompanyName = s.LogisticCompany.CompanyName,
                    CreatedAt = s.CreatedAt,
                    EstimatedDelivery = s.EstimatedDelivery
                })
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)total / pageSize);
            ViewBag.TotalCount = total;
            ViewBag.ActiveMenu = "shipments";
            return View(shipments);
        }

        // ===== ROUTES =====
        public async Task<IActionResult> Routes()
        {
            ViewData["Title"] = "Routes - CargoTrace";
            var routes = await _context.Routes
                .Include(r => r.LogisticCompany)
                .OrderBy(r => r.OriginCity)
                .ToListAsync();
            ViewBag.ActiveMenu = "routes";
            return View(routes);
        }

        [HttpGet]
        public async Task<IActionResult> CreateRoute()
        {
            ViewData["Title"] = "Create Route - CargoTrace";
            var vm = new RouteCreateViewModel
            {
                AvailableCompanies = await _context.LogisticCompanies.Where(c => c.IsActive).ToListAsync()
            };
            ViewBag.ActiveMenu = "routes";
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRoute(RouteCreateViewModel model)
        {
            ViewData["Title"] = "Create Route - CargoTrace";
            model.AvailableCompanies = await _context.LogisticCompanies.Where(c => c.IsActive).ToListAsync();

            if (!ModelState.IsValid)
                return View(model);

            var route = new Route
            {
                OriginCity = model.OriginCity,
                DestinationCity = model.DestinationCity,
                BasePrice = model.BasePrice,
                EstimatedDays = model.EstimatedDays,
                IsActive = model.IsActive,
                LogisticCompanyId = model.LogisticCompanyId ?? 1,
                CreatedAt = DateTime.UtcNow
            };

            _context.Routes.Add(route);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Route created successfully.";
            return RedirectToAction(nameof(Routes));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRoute(int id)
        {
            var route = await _context.Routes.FindAsync(id);
            if (route == null) return NotFound();

            _context.Routes.Remove(route);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Route deleted successfully.";
            return RedirectToAction(nameof(Routes));
        }

        // ===== REPORTS =====
        public async Task<IActionResult> Reports()
        {
            ViewData["Title"] = "Reports - CargoTrace";

            // SQLite: compute aggregates client-side for decimal columns
            var allPrices = await _context.Shipments
                .Where(s => s.PaymentStatus == PaymentStatus.Paid)
                .Select(s => s.Price).ToListAsync();
            ViewData["TotalRevenue"] = allPrices.Sum();

            var totalShipments = await _context.Shipments.CountAsync();
            ViewData["TotalShipments"] = totalShipments;
            ViewData["DeliveryRate"] = totalShipments > 0
                ? (double)await _context.Shipments.CountAsync(s => s.Status == ShipmentStatus.Delivered) / totalShipments * 100
                : 0.0;

            // Group monthly in memory to avoid SQLite decimal aggregation issue
            var allShipments = await _context.Shipments
                .Select(s => new { s.CreatedAt.Year, s.CreatedAt.Month, s.Price })
                .ToListAsync();

            var monthlyData = allShipments
                .GroupBy(s => new { s.Year, s.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count(), Revenue = g.Sum(s => s.Price) })
                .OrderByDescending(g => g.Year).ThenByDescending(g => g.Month)
                .Take(12)
                .ToList();

            ViewData["MonthlyData"] = monthlyData;
            ViewBag.ActiveMenu = "reports";
            return View();
        }
    }
}
