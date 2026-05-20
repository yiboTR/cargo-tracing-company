using CargoTracing.Data;
using CargoTracing.Filters;
using CargoTracing.Models;
using CargoTracing.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Route = CargoTracing.Models.Route;

namespace CargoTracing.Controllers
{
    [LogisticOnly]
    public class LogisticDashboardController : Controller
    {
        private readonly CargoTracingDbContext _context;
        public LogisticDashboardController(CargoTracingDbContext context) => _context = context;

        private int GetCompanyId() =>
            int.TryParse(HttpContext.Session.GetString("CompanyId"), out var id) ? id : 0;
        private int GetUserId() =>
            int.TryParse(HttpContext.Session.GetString("UserId"), out var id) ? id : 0;

        // ─── DASHBOARD ───────────────────────────────────────
        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Logistic Dashboard - CargoTrace";
            var cid = GetCompanyId();
            var company = await _context.LogisticCompanies.FindAsync(cid);

            // SQLite: decimal Sum must be computed client-side
            var revenuePrices = await _context.Shipments
                .Where(s => s.LogisticCompanyId == cid && s.PaymentStatus == PaymentStatus.Paid)
                .Select(s => s.Price).ToListAsync();

            var vm = new LogisticDashboardViewModel
            {
                CompanyName = company?.CompanyName ?? "Your Company",
                TotalShipments = await _context.Shipments.CountAsync(s => s.LogisticCompanyId == cid),
                ActiveShipments = await _context.Shipments.CountAsync(s => s.LogisticCompanyId == cid &&
                    (s.Status == ShipmentStatus.PickedUp || s.Status == ShipmentStatus.InTransit || s.Status == ShipmentStatus.OutForDelivery)),
                DeliveredShipments = await _context.Shipments.CountAsync(s => s.LogisticCompanyId == cid && s.Status == ShipmentStatus.Delivered),
                PendingShipments = await _context.Shipments.CountAsync(s => s.LogisticCompanyId == cid && s.Status == ShipmentStatus.Pending),
                TotalRevenue = revenuePrices.Sum(),
                RecentShipments = await _context.Shipments
                    .Include(s => s.Sender)
                    .Where(s => s.LogisticCompanyId == cid)
                    .OrderByDescending(s => s.CreatedAt)
                    .Take(10)
                    .Select(s => new ShipmentListViewModel
                    {
                        Id = s.Id, TrackingNumber = s.TrackingNumber,
                        SenderName = s.Sender.FullName, ReceiverName = s.ReceiverName,
                        OriginCity = s.OriginCity, DestinationCity = s.DestinationCity,
                        Status = s.Status, PaymentStatus = s.PaymentStatus,
                        Price = s.Price, Weight = s.Weight, CompanyName = "",
                        CreatedAt = s.CreatedAt, EstimatedDelivery = s.EstimatedDelivery
                    }).ToListAsync()
            };
            ViewBag.ActiveMenu = "dashboard";
            return View(vm);
        }

        // ─── SHIPMENTS ───────────────────────────────────────
        public async Task<IActionResult> Shipments(string? search, string? status, int page = 1)
        {
            ViewData["Title"] = "Company Shipments - CargoTrace";
            var cid = GetCompanyId();
            int pageSize = 10;

            var q = _context.Shipments.Include(s => s.Sender)
                .Where(s => s.LogisticCompanyId == cid).AsQueryable();
            if (!string.IsNullOrEmpty(search))
                q = q.Where(s => s.TrackingNumber.Contains(search) || s.ReceiverName.Contains(search));
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<ShipmentStatus>(status, out var se))
                q = q.Where(s => s.Status == se);

            var total = await q.CountAsync();
            var items = await q.OrderByDescending(s => s.CreatedAt)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(s => new ShipmentListViewModel
                {
                    Id = s.Id, TrackingNumber = s.TrackingNumber,
                    SenderName = s.Sender.FullName, ReceiverName = s.ReceiverName,
                    OriginCity = s.OriginCity, DestinationCity = s.DestinationCity,
                    Status = s.Status, PaymentStatus = s.PaymentStatus,
                    Price = s.Price, Weight = s.Weight, CompanyName = "",
                    CreatedAt = s.CreatedAt, EstimatedDelivery = s.EstimatedDelivery
                }).ToListAsync();

            ViewBag.Search = search; ViewBag.Status = status;
            ViewBag.CurrentPage = page; ViewBag.TotalPages = (int)Math.Ceiling((double)total / pageSize);
            ViewBag.TotalCount = total; ViewBag.ActiveMenu = "shipments";
            return View(items);
        }

        public async Task<IActionResult> ShipmentDetail(int id)
        {
            ViewData["Title"] = "Shipment Detail - CargoTrace";
            var cid = GetCompanyId();
            var s = await _context.Shipments
                .Include(x => x.Sender).Include(x => x.LogisticCompany)
                .Include(x => x.TrackingHistory.OrderByDescending(t => t.Timestamp))
                .FirstOrDefaultAsync(x => x.Id == id && x.LogisticCompanyId == cid);
            if (s == null) return NotFound();

            var vm = MapToDetail(s);
            ViewBag.ActiveMenu = "shipments";
            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> UpdateShipment(int id)
        {
            ViewData["Title"] = "Update Shipment - CargoTrace";
            var cid = GetCompanyId();
            var s = await _context.Shipments.FirstOrDefaultAsync(x => x.Id == id && x.LogisticCompanyId == cid);
            if (s == null) return NotFound();

            ViewBag.ActiveMenu = "shipments";
            return View(new ShipmentEditViewModel
            {
                Id = s.Id, TrackingNumber = s.TrackingNumber,
                Status = s.Status, PaymentStatus = s.PaymentStatus,
                Price = s.Price, EstimatedDelivery = s.EstimatedDelivery
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateShipment(ShipmentEditViewModel model)
        {
            ViewData["Title"] = "Update Shipment - CargoTrace";
            if (!ModelState.IsValid) return View(model);

            var cid = GetCompanyId();
            var s = await _context.Shipments.FirstOrDefaultAsync(x => x.Id == model.Id && x.LogisticCompanyId == cid);
            if (s == null) return NotFound();

            var uid = GetUserId();
            var oldStatus = s.Status;
            s.Status = model.Status; s.PaymentStatus = model.PaymentStatus;
            s.Price = model.Price; s.EstimatedDelivery = model.EstimatedDelivery;
            s.UpdatedAt = DateTime.UtcNow;
            if (model.Status == ShipmentStatus.Delivered && oldStatus != ShipmentStatus.Delivered)
                s.DeliveredAt = DateTime.UtcNow;

            if (oldStatus != model.Status)
                _context.ShipmentTrackings.Add(new ShipmentTracking
                {
                    ShipmentId = s.Id, Status = model.Status,
                    Location = model.Location ?? s.DestinationCity,
                    Note = model.Note ?? $"Status updated to {model.Status}",
                    Timestamp = DateTime.UtcNow, UpdatedByUserId = uid
                });

            _context.Update(s);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Shipment {s.TrackingNumber} updated.";
            return RedirectToAction(nameof(ShipmentDetail), new { id = s.Id });
        }

        // ─── ROUTES ──────────────────────────────────────────
        public async Task<IActionResult> Routes()
        {
            ViewData["Title"] = "My Routes - CargoTrace";
            var cid = GetCompanyId();
            var routes = await _context.Routes.Where(r => r.LogisticCompanyId == cid).OrderBy(r => r.OriginCity).ToListAsync();
            ViewBag.ActiveMenu = "routes";
            return View(routes);
        }

        [HttpGet]
        public IActionResult CreateRoute()
        {
            ViewData["Title"] = "Create Route - CargoTrace";
            ViewBag.ActiveMenu = "routes";
            return View(new RouteCreateViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRoute(RouteCreateViewModel model)
        {
            ViewData["Title"] = "Create Route - CargoTrace";
            if (!ModelState.IsValid) return View(model);

            _context.Routes.Add(new Route
            {
                OriginCity = model.OriginCity, DestinationCity = model.DestinationCity,
                BasePrice = model.BasePrice, EstimatedDays = model.EstimatedDays,
                IsActive = model.IsActive, LogisticCompanyId = GetCompanyId(),
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
            TempData["Success"] = "Route created successfully.";
            return RedirectToAction(nameof(Routes));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRoute(int id)
        {
            var cid = GetCompanyId();
            var route = await _context.Routes.FirstOrDefaultAsync(r => r.Id == id && r.LogisticCompanyId == cid);
            if (route == null) return NotFound();
            _context.Routes.Remove(route);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Route deleted.";
            return RedirectToAction(nameof(Routes));
        }

        // ─── COMPANY PROFILE ─────────────────────────────────
        [HttpGet]
        public async Task<IActionResult> CompanyProfile()
        {
            ViewData["Title"] = "Company Profile - CargoTrace";
            var cid = GetCompanyId();
            var company = await _context.LogisticCompanies
                .Include(c => c.Employees).Include(c => c.Shipments)
                .FirstOrDefaultAsync(c => c.Id == cid);
            if (company == null) return NotFound();

            ViewBag.ActiveMenu = "profile";
            return View(new CompanyProfileViewModel
            {
                Id = company.Id, CompanyName = company.CompanyName,
                TaxNumber = company.TaxNumber, Address = company.Address,
                City = company.City, Phone = company.Phone, Email = company.Email,
                CreatedAt = company.CreatedAt,
                TotalEmployees = company.Employees.Count,
                TotalShipments = company.Shipments.Count
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CompanyProfile(CompanyProfileViewModel model)
        {
            ViewData["Title"] = "Company Profile - CargoTrace";
            if (!ModelState.IsValid) return View(model);

            var cid = GetCompanyId();
            var company = await _context.LogisticCompanies.FindAsync(cid);
            if (company == null) return NotFound();

            company.CompanyName = model.CompanyName;
            company.TaxNumber = model.TaxNumber;
            company.Address = model.Address;
            company.City = model.City;
            company.Phone = model.Phone;
            company.Email = model.Email;
            company.UpdatedAt = DateTime.UtcNow;

            _context.Update(company);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Company profile updated successfully.";
            return RedirectToAction(nameof(CompanyProfile));
        }

        // ─── HELPER ──────────────────────────────────────────
        private static ShipmentDetailViewModel MapToDetail(Shipment s) => new()
        {
            Id = s.Id, TrackingNumber = s.TrackingNumber,
            SenderName = s.Sender.FullName, SenderPhone = s.Sender.Phone ?? "",
            ReceiverName = s.ReceiverName, ReceiverPhone = s.ReceiverPhone,
            ReceiverAddress = s.ReceiverAddress, ReceiverCity = s.ReceiverCity,
            OriginCity = s.OriginCity, DestinationCity = s.DestinationCity,
            Weight = s.Weight, Width = s.Width, Height = s.Height, Length = s.Length,
            Description = s.Description, Status = s.Status, PaymentStatus = s.PaymentStatus,
            Price = s.Price, CompanyName = s.LogisticCompany.CompanyName,
            CompanyPhone = s.LogisticCompany.Phone,
            CreatedAt = s.CreatedAt, EstimatedDelivery = s.EstimatedDelivery, DeliveredAt = s.DeliveredAt,
            TrackingHistory = s.TrackingHistory.Select(t => new TrackingHistoryItem
            {
                Status = t.Status, Location = t.Location, Note = t.Note, Timestamp = t.Timestamp
            }).ToList()
        };
    }
}
