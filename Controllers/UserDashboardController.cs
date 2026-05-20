using CargoTracing.Data;
using CargoTracing.Filters;
using CargoTracing.Models;
using CargoTracing.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CargoTracing.Controllers
{
    [UserOnly]
    public class UserDashboardController : Controller
    {
        private readonly CargoTracingDbContext _context;

        public UserDashboardController(CargoTracingDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "My Dashboard - CargoTrace";
            var userId = int.Parse(HttpContext.Session.GetString("UserId")!);

            var vm = new UserDashboardViewModel
            {
                UserName = HttpContext.Session.GetString("FullName") ?? "",
                TotalShipments = await _context.Shipments.CountAsync(s => s.SenderId == userId),
                PendingShipments = await _context.Shipments.CountAsync(s => s.SenderId == userId && s.Status == ShipmentStatus.Pending),
                DeliveredShipments = await _context.Shipments.CountAsync(s => s.SenderId == userId && s.Status == ShipmentStatus.Delivered),
                RecentShipments = await _context.Shipments
                    .Include(s => s.LogisticCompany)
                    .Where(s => s.SenderId == userId)
                    .OrderByDescending(s => s.CreatedAt)
                    .Take(5)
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
                        CreatedAt = s.CreatedAt
                    })
                    .ToListAsync()
            };

            return View(vm);
        }

        public async Task<IActionResult> MyShipments(string? search, string? status, int page = 1)
        {
            ViewData["Title"] = "My Shipments - CargoTrace";
            var userId = int.Parse(HttpContext.Session.GetString("UserId")!);
            int pageSize = 10;

            var query = _context.Shipments
                .Include(s => s.LogisticCompany)
                .Where(s => s.SenderId == userId)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(s => s.TrackingNumber.Contains(search) || s.ReceiverName.Contains(search));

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

            return View(shipments);
        }

        [HttpGet]
        public async Task<IActionResult> NewShipment()
        {
            ViewData["Title"] = "New Shipment - CargoTrace";
            var vm = new ShipmentCreateViewModel
            {
                AvailableCompanies = await _context.LogisticCompanies.Where(c => c.IsActive).ToListAsync()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NewShipment(ShipmentCreateViewModel model)
        {
            ViewData["Title"] = "New Shipment - CargoTrace";
            model.AvailableCompanies = await _context.LogisticCompanies.Where(c => c.IsActive).ToListAsync();

            if (!ModelState.IsValid)
                return View(model);

            var userId = int.Parse(HttpContext.Session.GetString("UserId")!);

            var route = await _context.Routes.FirstOrDefaultAsync(r =>
                r.LogisticCompanyId == model.LogisticCompanyId &&
                r.OriginCity == model.OriginCity &&
                r.DestinationCity == model.DestinationCity &&
                r.IsActive);

            decimal price = route != null ? route.BasePrice + (model.Weight * 2) : model.Weight * 5;
            int estimatedDays = route?.EstimatedDays ?? 5;

            var shipment = new Shipment
            {
                TrackingNumber = GenerateTrackingNumber(),
                SenderId = userId,
                ReceiverName = model.ReceiverName,
                ReceiverPhone = model.ReceiverPhone,
                ReceiverAddress = model.ReceiverAddress,
                ReceiverCity = model.ReceiverCity,
                OriginCity = model.OriginCity,
                DestinationCity = model.DestinationCity,
                Weight = model.Weight,
                Width = model.Width,
                Height = model.Height,
                Length = model.Length,
                Description = model.Description,
                LogisticCompanyId = model.LogisticCompanyId,
                Status = ShipmentStatus.Pending,
                PaymentStatus = PaymentStatus.Pending,
                Price = price,
                EstimatedDelivery = DateTime.UtcNow.AddDays(estimatedDays),
                CreatedAt = DateTime.UtcNow
            };

            _context.Shipments.Add(shipment);
            await _context.SaveChangesAsync();

            // Add initial tracking
            _context.ShipmentTrackings.Add(new ShipmentTracking
            {
                ShipmentId = shipment.Id,
                Status = ShipmentStatus.Pending,
                Location = model.OriginCity,
                Note = "Shipment created and awaiting pickup.",
                Timestamp = DateTime.UtcNow,
                UpdatedByUserId = userId
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Shipment created! Tracking number: {shipment.TrackingNumber}";
            return RedirectToAction(nameof(ShipmentDetail), new { id = shipment.Id });
        }

        public async Task<IActionResult> ShipmentDetail(int id)
        {
            ViewData["Title"] = "Shipment Detail - CargoTrace";
            var userId = int.Parse(HttpContext.Session.GetString("UserId")!);

            var shipment = await _context.Shipments
                .Include(s => s.Sender)
                .Include(s => s.LogisticCompany)
                .Include(s => s.TrackingHistory.OrderByDescending(t => t.Timestamp))
                .FirstOrDefaultAsync(s => s.Id == id && s.SenderId == userId);

            if (shipment == null) return NotFound();

            var vm = new ShipmentDetailViewModel
            {
                Id = shipment.Id,
                TrackingNumber = shipment.TrackingNumber,
                SenderName = shipment.Sender.FullName,
                SenderPhone = shipment.Sender.Phone ?? "",
                ReceiverName = shipment.ReceiverName,
                ReceiverPhone = shipment.ReceiverPhone,
                ReceiverAddress = shipment.ReceiverAddress,
                ReceiverCity = shipment.ReceiverCity,
                OriginCity = shipment.OriginCity,
                DestinationCity = shipment.DestinationCity,
                Weight = shipment.Weight,
                Width = shipment.Width,
                Height = shipment.Height,
                Length = shipment.Length,
                Description = shipment.Description,
                Status = shipment.Status,
                PaymentStatus = shipment.PaymentStatus,
                Price = shipment.Price,
                CompanyName = shipment.LogisticCompany.CompanyName,
                CompanyPhone = shipment.LogisticCompany.Phone,
                CreatedAt = shipment.CreatedAt,
                EstimatedDelivery = shipment.EstimatedDelivery,
                DeliveredAt = shipment.DeliveredAt,
                TrackingHistory = shipment.TrackingHistory.Select(t => new TrackingHistoryItem
                {
                    Status = t.Status,
                    Location = t.Location,
                    Note = t.Note,
                    Timestamp = t.Timestamp
                }).ToList()
            };

            return View(vm);
        }

        private static string GenerateTrackingNumber()
        {
            return "CT" + DateTime.UtcNow.Ticks.ToString().Substring(8) + new Random().Next(100, 999);
        }
    }
}
