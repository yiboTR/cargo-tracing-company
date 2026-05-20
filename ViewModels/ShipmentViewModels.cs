using System.ComponentModel.DataAnnotations;
using CargoTracing.Models;

namespace CargoTracing.ViewModels
{
    public class ShipmentCreateViewModel
    {
        [Required(ErrorMessage = "Receiver name is required")]
        [MaxLength(150)]
        [Display(Name = "Receiver Name")]
        public string ReceiverName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Receiver phone is required")]
        [Phone(ErrorMessage = "Invalid phone number")]
        [Display(Name = "Receiver Phone")]
        public string ReceiverPhone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Receiver address is required")]
        [MaxLength(200)]
        [Display(Name = "Receiver Address")]
        public string ReceiverAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "Receiver city is required")]
        [MaxLength(100)]
        [Display(Name = "Receiver City")]
        public string ReceiverCity { get; set; } = string.Empty;

        [Required(ErrorMessage = "Origin city is required")]
        [MaxLength(100)]
        [Display(Name = "Origin City")]
        public string OriginCity { get; set; } = string.Empty;

        [Required(ErrorMessage = "Destination city is required")]
        [MaxLength(100)]
        [Display(Name = "Destination City")]
        public string DestinationCity { get; set; } = string.Empty;

        [Required(ErrorMessage = "Weight is required")]
        [Range(0.1, 9999, ErrorMessage = "Weight must be between 0.1 and 9999 kg")]
        [Display(Name = "Weight (kg)")]
        public decimal Weight { get; set; }

        [Range(0.1, 999, ErrorMessage = "Width must be between 0.1 and 999 cm")]
        [Display(Name = "Width (cm)")]
        public decimal Width { get; set; }

        [Range(0.1, 999, ErrorMessage = "Height must be between 0.1 and 999 cm")]
        [Display(Name = "Height (cm)")]
        public decimal Height { get; set; }

        [Range(0.1, 999, ErrorMessage = "Length must be between 0.1 and 999 cm")]
        [Display(Name = "Length (cm)")]
        public decimal Length { get; set; }

        [MaxLength(500)]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Please select a logistic company")]
        [Display(Name = "Logistic Company")]
        public int LogisticCompanyId { get; set; }

        public List<LogisticCompany> AvailableCompanies { get; set; } = new();
    }

    public class ShipmentEditViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Tracking Number")]
        public string TrackingNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Status is required")]
        [Display(Name = "Status")]
        public ShipmentStatus Status { get; set; }

        [Required(ErrorMessage = "Payment status is required")]
        [Display(Name = "Payment Status")]
        public PaymentStatus PaymentStatus { get; set; }

        [Required(ErrorMessage = "Price is required")]
        [Range(0.01, 999999, ErrorMessage = "Price must be positive")]
        [Display(Name = "Price")]
        public decimal Price { get; set; }

        [Display(Name = "Estimated Delivery")]
        [DataType(DataType.Date)]
        public DateTime? EstimatedDelivery { get; set; }

        [Display(Name = "Note")]
        [MaxLength(500)]
        public string? Note { get; set; }

        [Display(Name = "Current Location")]
        [MaxLength(200)]
        public string? Location { get; set; }
    }

    public class ShipmentListViewModel
    {
        public int Id { get; set; }
        public string TrackingNumber { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string ReceiverName { get; set; } = string.Empty;
        public string OriginCity { get; set; } = string.Empty;
        public string DestinationCity { get; set; } = string.Empty;
        public ShipmentStatus Status { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public decimal Price { get; set; }
        public decimal Weight { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? EstimatedDelivery { get; set; }
    }

    public class ShipmentDetailViewModel
    {
        public int Id { get; set; }
        public string TrackingNumber { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string SenderPhone { get; set; } = string.Empty;
        public string ReceiverName { get; set; } = string.Empty;
        public string ReceiverPhone { get; set; } = string.Empty;
        public string ReceiverAddress { get; set; } = string.Empty;
        public string ReceiverCity { get; set; } = string.Empty;
        public string OriginCity { get; set; } = string.Empty;
        public string DestinationCity { get; set; } = string.Empty;
        public decimal Weight { get; set; }
        public decimal Width { get; set; }
        public decimal Height { get; set; }
        public decimal Length { get; set; }
        public string? Description { get; set; }
        public ShipmentStatus Status { get; set; }
        public PaymentStatus PaymentStatus { get; set; }
        public decimal Price { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string CompanyPhone { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? EstimatedDelivery { get; set; }
        public DateTime? DeliveredAt { get; set; }
        public List<TrackingHistoryItem> TrackingHistory { get; set; } = new();
    }

    public class TrackingHistoryItem
    {
        public ShipmentStatus Status { get; set; }
        public string Location { get; set; } = string.Empty;
        public string? Note { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class TrackShipmentViewModel
    {
        [Display(Name = "Tracking Number")]
        public string? TrackingNumber { get; set; }
        public ShipmentDetailViewModel? Result { get; set; }
        public bool Searched { get; set; }
    }
}
