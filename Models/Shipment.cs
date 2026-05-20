using System.ComponentModel.DataAnnotations;

namespace CargoTracing.Models
{
    public class Shipment
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string TrackingNumber { get; set; } = string.Empty;

        public int SenderId { get; set; }
        public User Sender { get; set; } = null!;

        [Required]
        [MaxLength(150)]
        public string ReceiverName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string ReceiverPhone { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string ReceiverAddress { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string ReceiverCity { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string OriginCity { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string DestinationCity { get; set; } = string.Empty;

        public decimal Weight { get; set; }

        public decimal Width { get; set; }
        public decimal Height { get; set; }
        public decimal Length { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }

        public ShipmentStatus Status { get; set; } = ShipmentStatus.Pending;

        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

        public decimal Price { get; set; }

        public int LogisticCompanyId { get; set; }
        public LogisticCompany LogisticCompany { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public DateTime? EstimatedDelivery { get; set; }
        public DateTime? DeliveredAt { get; set; }

        // Navigation
        public ICollection<ShipmentTracking> TrackingHistory { get; set; } = new List<ShipmentTracking>();
    }
}
