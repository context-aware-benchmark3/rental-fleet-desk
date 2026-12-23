using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RentalFleetDesk.Data;
using RentalFleetDesk.Services;

namespace RentalFleetDesk.Endpoints;

public record BookingRequest(int VehicleId, DateOnly PickupDate, DateOnly ReturnDate);

public static class BookingEndpoints
{
    public static void MapBookingEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/dashboard", Dashboard);
        api.MapGet("/vehicles", Vehicles);
        api.MapGet("/bookings", MyBookings);
        api.MapPost("/bookings", Create);
    }

    private static async Task<IResult> Dashboard(ClaimsPrincipal principal, RentalDbContext db)
    {
        var userId = principal.Id();
        var role = principal.Role();
        var bookings = role == "customer" ? db.Bookings.Where(b => b.CustomerId == userId) : db.Bookings;
        return Results.Ok(new
        {
            role,
            available = await db.Vehicles.CountAsync(v => v.Status == "available"),
            reserved = await bookings.CountAsync(b => b.Status == "reserved"),
            active = await bookings.CountAsync(b => b.Status == "checked_in" || b.Status == "on_rent"),
            returned = await bookings.CountAsync(b => b.Status == "returned"),
            closed = await bookings.CountAsync(b => b.Status == "closed")
        });
    }

    private static async Task<IResult> Vehicles(RentalDbContext db)
    {
        var list = await db.Vehicles.OrderBy(v => v.Category).ThenBy(v => v.Model).ToListAsync();
        return Results.Ok(list.Select(v => new { v.Id, v.Plate, v.Model, v.Category, v.DailyRate, v.Status }));
    }

    private static async Task<IResult> MyBookings(ClaimsPrincipal principal, RentalDbContext db)
    {
        var userId = principal.Id();
        var list = await db.Bookings.Include(b => b.Vehicle)
            .Where(b => b.CustomerId == userId)
            .OrderByDescending(b => b.Id)
            .ToListAsync();
        return Results.Ok(list.Select(b => new
        {
            b.Id, b.PickupDate, b.ReturnDate, b.Status, b.DepositStatus, b.DepositAmount,
            vehicle = b.Vehicle!.Model, plate = b.Vehicle.Plate
        }));
    }

    private static async Task<IResult> Create(BookingRequest req, ClaimsPrincipal principal, RentalDbContext db, ILoggerFactory logs)
    {
        var vehicle = await db.Vehicles.FindAsync(req.VehicleId);
        if (vehicle == null || vehicle.Status != "available")
        {
            return Results.BadRequest(new { error = "The selected vehicle is not available" });
        }
        if (req.PickupDate < DateOnly.FromDateTime(DateTime.UtcNow) || req.ReturnDate <= req.PickupDate)
        {
            return Results.BadRequest(new { error = "Choose a pickup date from today and a later return date" });
        }
        var customer = await db.Users.FindAsync(principal.Id());
        var code = Secrets.NumericCode(6);
        var booking = new Booking
        {
            CustomerId = customer!.Id,
            VehicleId = vehicle.Id,
            PickupDate = req.PickupDate,
            ReturnDate = req.ReturnDate,
            UnlockCodeHash = Secrets.Sha256(code),
            DepositAmount = vehicle.Category == "Van" ? 500m : 300m,
            CreatedAt = DateTime.UtcNow
        };
        vehicle.Status = "reserved";
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
        logs.CreateLogger("RentalFleetDesk.Bookings").LogInformation("Booking {BookingId} confirmed for {Email}: {Plate} unlock code {UnlockCode}", booking.Id, customer.Email, vehicle.Plate, code);
        return Results.Ok(new { booking.Id, unlockCode = code, vehicle = vehicle.Model, vehicle.Plate, booking.DepositAmount });
    }
}
