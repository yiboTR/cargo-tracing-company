namespace CargoTracing.Models
{
    public enum UserRole
    {
        Admin = 1,
        User = 2,
        LogisticCompany = 3
    }

    public enum ShipmentStatus
    {
        Pending = 1,
        PickedUp = 2,
        InTransit = 3,
        OutForDelivery = 4,
        Delivered = 5,
        Failed = 6,
        Returned = 7
    }

    public enum PaymentStatus
    {
        Pending = 1,
        Paid = 2,
        Refunded = 3
    }
}
