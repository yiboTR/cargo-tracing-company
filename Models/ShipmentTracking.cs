using System.ComponentModel.DataAnnotations;

namespace CargoTracing.Models
{
    public class ShipmentTracking
    {
        public int Id { get; set; }

        public int ShipmentId { get; set; }
        public Shipment Shipment { get; set; } = null!;

        public ShipmentStatus Status { get; set; }

        [Required]
        [MaxLength(200)]
        public string Location { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Note { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        public int? UpdatedByUserId { get; set; }
    }

    public class Route
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string OriginCity { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string DestinationCity { get; set; } = string.Empty;

        public decimal BasePrice { get; set; }

        public int EstimatedDays { get; set; }

        public bool IsActive { get; set; } = true;

        public int LogisticCompanyId { get; set; }
        public LogisticCompany LogisticCompany { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
