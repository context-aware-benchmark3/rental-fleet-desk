using RentalFleetDesk.Services;

namespace RentalFleetDesk.Data;

public static class Seeder
{
    public static void Run(RentalDbContext db)
    {
        var users = new[]
        {
            NewUser("admin@coastline-rentals.test", "Admin#Coast24", "Morgan Reyes", "admin", "+44 20 7946 0101", "Coastline Rentals HQ, 12 Harbour Way, Bristol BS1 5TY"),
            NewUser("dana.whitlock@coastline-rentals.test", "Counter#Dana1", "Dana Whitlock", "agent", "+44 20 7946 0144", "Bristol Airport Desk, Lulsgate BS48 3DY"),
            NewUser("lena.hart@example.com", "Drive#Lena2024", "Lena Hart", "customer", "+44 7700 900123", "48 Clifton Down Road, Bristol BS8 4AH"),
            NewUser("omar.haddad@example.com", "Drive#Omar2024", "Omar Haddad", "customer", "+44 7700 900456", "7 Redland Grove, Bristol BS6 6PR"),
            NewUser("sofia.marin@example.com", "Drive#Sofia2024", "Sofia Marin", "customer", "+44 7700 900789", "22 Queen Square, Bath BA1 2HN")
        };
        db.Users.AddRange(users);

        var vehicles = new[]
        {
            new Vehicle { Plate = "CR21 KXA", Model = "Volkswagen Golf", Category = "Compact", DailyRate = 42m, Odometer = 18420 },
            new Vehicle { Plate = "CR22 MZD", Model = "Toyota Corolla Hybrid", Category = "Compact", DailyRate = 45m, Odometer = 9310 },
            new Vehicle { Plate = "CR23 PLT", Model = "Skoda Octavia Estate", Category = "Estate", DailyRate = 58m, Odometer = 12775 },
            new Vehicle { Plate = "CR22 EVB", Model = "Kia Niro EV", Category = "Electric", DailyRate = 64m, Odometer = 7610 },
            new Vehicle { Plate = "CR21 VNQ", Model = "Ford Transit Custom", Category = "Van", DailyRate = 79m, Odometer = 30455 },
            new Vehicle { Plate = "CR23 SUV", Model = "Nissan Qashqai", Category = "SUV", DailyRate = 66m, Odometer = 5140 }
        };
        db.Vehicles.AddRange(vehicles);
        db.SaveChanges();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        vehicles[0].Status = "reserved";
        vehicles[1].Status = "rented";
        vehicles[2].Status = "rented";
        db.Bookings.AddRange(
            new Booking
            {
                CustomerId = users[2].Id, VehicleId = vehicles[0].Id, PickupDate = today, ReturnDate = today.AddDays(3),
                Status = "reserved", UnlockCodeHash = Secrets.Sha256("731804"), DepositAmount = 300m, CreatedAt = DateTime.UtcNow.AddDays(-4)
            },
            new Booking
            {
                CustomerId = users[3].Id, VehicleId = vehicles[1].Id, PickupDate = today, ReturnDate = today.AddDays(5),
                Status = "checked_in", UnlockCodeHash = Secrets.Sha256("482913"), LicenseLast4 = "9OM2", DepositAmount = 300m,
                DepositAuthorization = "auth_5f2c81d0a9e4", CardLast4 = "4242", DepositStatus = "held", CreatedAt = DateTime.UtcNow.AddDays(-6)
            },
            new Booking
            {
                CustomerId = users[4].Id, VehicleId = vehicles[2].Id, PickupDate = today.AddDays(-4), ReturnDate = today,
                Status = "returned", UnlockCodeHash = Secrets.Sha256("118560"), LicenseLast4 = "7SM1", DepositAmount = 400m,
                DepositAuthorization = "auth_93b7e4420c1f", CardLast4 = "0005", DepositStatus = "held", CreatedAt = DateTime.UtcNow.AddDays(-9)
            });
        db.SaveChanges();
    }

    private static User NewUser(string email, string password, string name, string role, string phone, string address)
    {
        var user = new User { Email = email, FullName = name, Role = role, Phone = phone, Address = address };
        user.PasswordHash = Secrets.HashPassword(user, password);
        return user;
    }
}
