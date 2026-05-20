using CargoTracing.Data;
using CargoTracing.Models;
using CargoTracing.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CargoTracing.Controllers
{
    public class HomeController : Controller
    {
        private readonly CargoTracingDbContext _context;

        public HomeController(CargoTracingDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            ViewData["Title"] = "CargoTrace - Smart Cargo Tracking System";

            if (HttpContext.Session.GetString("UserId") != null)
            {
                var roleStr = HttpContext.Session.GetString("Role");
                if (roleStr != null && Enum.TryParse<UserRole>(roleStr, out var role))
                {
                    return role switch
                    {
                        UserRole.Admin => RedirectToAction("Index", "Admin"),
                        UserRole.LogisticCompany => RedirectToAction("Index", "LogisticDashboard"),
                        _ => RedirectToAction("Index", "UserDashboard")
                    };
                }
            }

            ViewData["TotalShipments"] = _context.Shipments.Count();
            ViewData["TotalCompanies"] = _context.LogisticCompanies.Count(c => c.IsActive);
            ViewData["DeliveredShipments"] = _context.Shipments.Count(s => s.Status == ShipmentStatus.Delivered);
            return View();
        }

        public async Task<IActionResult> Track(string? trackingNumber)
        {
            ViewData["Title"] = "Track Your Shipment - CargoTrace";
            var vm = new TrackShipmentViewModel { TrackingNumber = trackingNumber };

            if (!string.IsNullOrEmpty(trackingNumber))
            {
                vm.Searched = true;
                var shipment = await _context.Shipments
                    .Include(s => s.Sender)
                    .Include(s => s.LogisticCompany)
                    .Include(s => s.TrackingHistory.OrderByDescending(t => t.Timestamp))
                    .FirstOrDefaultAsync(s => s.TrackingNumber == trackingNumber.Trim().ToUpper());

                if (shipment != null)
                {
                    vm.Result = new ShipmentDetailViewModel
                    {
                        Id = shipment.Id,
                        TrackingNumber = shipment.TrackingNumber,
                        SenderName = shipment.Sender.FullName,
                        SenderPhone = "",
                        ReceiverName = shipment.ReceiverName,
                        ReceiverPhone = shipment.ReceiverPhone,
                        ReceiverAddress = shipment.ReceiverAddress,
                        ReceiverCity = shipment.ReceiverCity,
                        OriginCity = shipment.OriginCity,
                        DestinationCity = shipment.DestinationCity,
                        Weight = shipment.Weight,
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
                }
            }

            return View(vm);
        }

        public IActionResult Error()
        {
            ViewData["Title"] = "Error - CargoTrace";
            return View();
        }

        public IActionResult AccessDenied()
        {
            ViewData["Title"] = "Access Denied - CargoTrace";
            TempData["Error"] = "You do not have permission to access this page.";
            return View();
        }
    }
}
