using System.ComponentModel.DataAnnotations;
using CargoTracing.Models;

namespace CargoTracing.ViewModels
{
    public class UserCreateViewModel
    {
        [Required(ErrorMessage = "Full name is required")]
        [MaxLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Username is required")]
        [MaxLength(50)]
        [MinLength(3)]
        [Display(Name = "Username")]
        public string Username { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Phone")]
        public string? Phone { get; set; }

        [Required(ErrorMessage = "Role is required")]
        [Display(Name = "Role")]
        public UserRole Role { get; set; }

        [Display(Name = "Logistic Company")]
        public int? LogisticCompanyId { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [MinLength(8)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
        public List<LogisticCompany> AvailableCompanies { get; set; } = new();
    }

    public class UserEditViewModel
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        [Display(Name = "Username")]
        public string Username { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Phone")]
        public string? Phone { get; set; }

        [Required]
        [Display(Name = "Role")]
        public UserRole Role { get; set; }

        [Display(Name = "Logistic Company")]
        public int? LogisticCompanyId { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        public List<LogisticCompany> AvailableCompanies { get; set; } = new();
    }

    public class UserListViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public UserRole Role { get; set; }
        public bool IsActive { get; set; }
        public string? CompanyName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalShipments { get; set; }
        public int TotalCompanies { get; set; }
        public int PendingShipments { get; set; }
        public int InTransitShipments { get; set; }
        public int DeliveredShipments { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<ShipmentListViewModel> RecentShipments { get; set; } = new();
    }

    public class UserDashboardViewModel
    {
        public string UserName { get; set; } = string.Empty;
        public int TotalShipments { get; set; }
        public int PendingShipments { get; set; }
        public int DeliveredShipments { get; set; }
        public List<ShipmentListViewModel> RecentShipments { get; set; } = new();
    }

    public class LogisticDashboardViewModel
    {
        public string CompanyName { get; set; } = string.Empty;
        public int TotalShipments { get; set; }
        public int ActiveShipments { get; set; }
        public int DeliveredShipments { get; set; }
        public int PendingShipments { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<ShipmentListViewModel> RecentShipments { get; set; } = new();
    }

    // Logistic Company ViewModels
    public class CompanyCreateViewModel
    {
        [Required(ErrorMessage = "Company name is required")]
        [MaxLength(150)]
        [Display(Name = "Company Name")]
        public string CompanyName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tax number is required")]
        [MaxLength(50)]
        [Display(Name = "Tax Number")]
        public string TaxNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Address is required")]
        [MaxLength(200)]
        [Display(Name = "Address")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required")]
        [MaxLength(100)]
        [Display(Name = "City")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone is required")]
        [Phone]
        [Display(Name = "Phone")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }

    // Company Profile ViewModel (for logistic company self-edit)
    public class CompanyProfileViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Company name is required")]
        [MaxLength(150)]
        [Display(Name = "Company Name")]
        public string CompanyName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tax number is required")]
        [MaxLength(50)]
        [Display(Name = "Tax Number")]
        public string TaxNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Address is required")]
        [MaxLength(200)]
        [Display(Name = "Address")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required")]
        [MaxLength(100)]
        [Display(Name = "City")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone is required")]
        [Phone(ErrorMessage = "Invalid phone number")]
        [Display(Name = "Phone")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Created At")]
        public DateTime CreatedAt { get; set; }

        [Display(Name = "Total Employees")]
        public int TotalEmployees { get; set; }

        [Display(Name = "Total Shipments")]
        public int TotalShipments { get; set; }
    }

    // Route ViewModels
    public class RouteCreateViewModel
    {
        [Required(ErrorMessage = "Origin city is required")]
        [MaxLength(100)]
        [Display(Name = "Origin City")]
        public string OriginCity { get; set; } = string.Empty;

        [Required(ErrorMessage = "Destination city is required")]
        [MaxLength(100)]
        [Display(Name = "Destination City")]
        public string DestinationCity { get; set; } = string.Empty;

        [Required(ErrorMessage = "Base price is required")]
        [Range(0.01, 999999)]
        [Display(Name = "Base Price ($)")]
        public decimal BasePrice { get; set; }

        [Required]
        [Range(1, 365)]
        [Display(Name = "Estimated Days")]
        public int EstimatedDays { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public int? LogisticCompanyId { get; set; }
        public List<LogisticCompany> AvailableCompanies { get; set; } = new();
    }

    // Delete Account ViewModel
    public class DeleteAccountViewModel
    {
        [Required(ErrorMessage = "Please confirm your password to delete the account")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        public string Password { get; set; } = string.Empty;
    }
}
