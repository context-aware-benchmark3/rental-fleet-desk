using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RentalFleetDesk.Data;
using RentalFleetDesk.Services;

namespace RentalFleetDesk.Endpoints;

public record CheckInRequest(string LicenseNumber, DateOnly LicenseExpiry, string CardNumber, string CardExpiry, string CardHolder);

public static class CounterEndpoints
{
    public static void MapCounterEndpoints(this RouteGroupBuilder counter)
    {
        counter.MapGet("/bookings", List);
        counter.MapPost("/bookings/{id:int}/check-in", CheckIn);
        counter.MapPost("/bookings/{id:int}/close", Close);
    }

    private static async Task<IResult> List(RentalDbContext db)
    {
        var list = await db.Bookings.Include(b => b.Vehicle).Include(b => b.Customer)
            .Where(b => b.Status != "closed")
            .OrderBy(b => b.PickupDate)
            .ToListAsync();
        return Results.Ok(list.Select(b => new
        {
            b.Id, b.PickupDate, b.ReturnDate, b.Status, b.DepositStatus, b.DepositAmount, b.CardLast4,
            customer = b.Customer!.FullName, vehicle = b.Vehicle!.Model, plate = b.Vehicle.Plate
        }));
    }

    private static async Task<IResult> CheckIn(int id, CheckInRequest req, ClaimsPrincipal principal, RentalDbContext db, PaymentGateway gateway, AuditService audit, ILoggerFactory logs)
    {
        var booking = await db.Bookings.Include(b => b.Customer).Include(b => b.Vehicle).FirstOrDefaultAsync(b => b.Id == id);
        if (booking == null)
        {
            return Results.NotFound(new { error = "Booking not found" });
        }
        if (booking.Status != "reserved")
        {
            return Results.Conflict(new { error = "Only reserved bookings can be checked in" });
        }
        try
        {
            if (string.IsNullOrWhiteSpace(req.LicenseNumber) || req.LicenseNumber.Trim().Length < 8)
            {
                throw new InvalidOperationException("Driving licence number is incomplete");
            }
            if (req.LicenseExpiry < booking.ReturnDate)
            {
                throw new InvalidOperationException("Driving licence expires before the return date");
            }
            var authorization = gateway.AuthorizeDeposit(req.CardNumber ?? "", req.CardExpiry ?? "", booking.DepositAmount);
            var digits = new string(req.CardNumber!.Where(char.IsDigit).ToArray());
            booking.LicenseLast4 = req.LicenseNumber.Trim()[^4..];
            booking.CardLast4 = digits[^4..];
            booking.DepositAuthorization = authorization;
            booking.DepositStatus = "held";
            booking.Status = "checked_in";
            booking.Vehicle!.Status = "rented";
            await db.SaveChangesAsync();
            audit.DepositCaptured(principal.Id(), booking.Id, booking.Customer!.Email, digits, req.CardExpiry!, booking.DepositAmount);
            return Results.Ok(new { booking.Id, booking.Status, booking.DepositStatus, booking.CardLast4 });
        }
        catch (InvalidOperationException ex)
        {
            logs.CreateLogger("RentalFleetDesk.Counter").LogError(ex, "Check-in failed for booking {BookingId} customer {Email}: {CheckIn}", booking.Id, booking.Customer!.Email, req);
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static async Task<IResult> Close(int id, ClaimsPrincipal principal, RentalDbContext db, RefundQueue refunds, AuditService audit)
    {
        var booking = await db.Bookings.Include(b => b.Vehicle).FirstOrDefaultAsync(b => b.Id == id);
        if (booking == null)
        {
            return Results.NotFound(new { error = "Booking not found" });
        }
        if (booking.Status != "returned" && booking.Status != "checked_in" && booking.Status != "on_rent")
        {
            return Results.Conflict(new { error = "This booking cannot be closed yet" });
        }
        booking.Status = "closed";
        booking.Vehicle!.Status = "available";
        await db.SaveChangesAsync();
        audit.BookingClosed(principal.Id(), booking.Id);
        await refunds.EnqueueAsync(booking.Id);
        return Results.Ok(new { booking.Id, booking.Status, refund = "queued" });
    }
}
