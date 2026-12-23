namespace RentalFleetDesk.Data;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Role { get; set; } = "customer";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
}

public class Vehicle
{
    public int Id { get; set; }
    public string Plate { get; set; } = "";
    public string Model { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal DailyRate { get; set; }
    public int Odometer { get; set; }
    public string Status { get; set; } = "available";
}

public class Booking
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public User? Customer { get; set; }
    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
    public DateOnly PickupDate { get; set; }
    public DateOnly ReturnDate { get; set; }
    public string Status { get; set; } = "reserved";
    public string UnlockCodeHash { get; set; } = "";
    public string? LicenseLast4 { get; set; }
    public decimal DepositAmount { get; set; }
    public string? DepositAuthorization { get; set; }
    public string? CardLast4 { get; set; }
    public string DepositStatus { get; set; } = "none";
    public DateTime CreatedAt { get; set; }
}

public class PasswordReset
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string CodeHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public bool Used { get; set; }
}

public class PartnerKey
{
    public int Id { get; set; }
    public string Partner { get; set; } = "";
    public string Prefix { get; set; } = "";
    public string KeyHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class VehicleEvent
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public int? BookingId { get; set; }
    public string Type { get; set; } = "";
    public int Odometer { get; set; }
    public int FuelLevel { get; set; }
    public DateTime ReceivedAt { get; set; }
}
