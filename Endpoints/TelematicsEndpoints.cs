using Microsoft.EntityFrameworkCore;
using RentalFleetDesk.Data;
using RentalFleetDesk.Services;

namespace RentalFleetDesk.Endpoints;

public record VehicleEventRequest(string Plate, string Type, string? Code, int Odometer, int FuelLevel, double Latitude, double Longitude);

public static class TelematicsEndpoints
{
    public static void MapTelematicsEndpoints(this WebApplication app)
    {
        var v1 = app.MapGroup("/api/v1").AddEndpointFilter(RequirePartnerKey);
        v1.MapPost("/vehicle-events", Receive);
    }

    private static async ValueTask<object?> RequirePartnerKey(EndpointFilterInvocationContext ctx, EndpointFilterDelegate next)
    {
        var header = ctx.HttpContext.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.Ordinal))
        {
            return Results.Unauthorized();
        }
        var db = ctx.HttpContext.RequestServices.GetRequiredService<RentalDbContext>();
        var hash = Secrets.Sha256(header["Bearer ".Length..].Trim());
        if (!await db.PartnerKeys.AnyAsync(k => k.KeyHash == hash))
        {
            return Results.Unauthorized();
        }
        return await next(ctx);
    }

    private static async Task<IResult> Receive(VehicleEventRequest req, RentalDbContext db)
    {
        var vehicle = await db.Vehicles.FirstOrDefaultAsync(v => v.Plate == req.Plate);
        if (vehicle == null)
        {
            return Results.NotFound(new { error = "Unknown vehicle" });
        }
        var booking = await db.Bookings
            .Where(b => b.VehicleId == vehicle.Id && (b.Status == "checked_in" || b.Status == "on_rent"))
            .OrderByDescending(b => b.Id)
            .FirstOrDefaultAsync();
        var result = "recorded";
        if (req.Type == "unlock")
        {
            if (booking == null || booking.UnlockCodeHash != Secrets.Sha256(req.Code ?? ""))
            {
                return Results.Json(new { unlocked = false }, statusCode: 403);
            }
            booking.Status = "on_rent";
            result = "unlocked";
        }
        else if (req.Type == "return")
        {
            if (booking == null)
            {
                return Results.Conflict(new { error = "No active rental for this vehicle" });
            }
            booking.Status = "returned";
            vehicle.Odometer = Math.Max(vehicle.Odometer, req.Odometer);
            result = "returned";
        }
        else
        {
            return Results.BadRequest(new { error = "Unsupported event type" });
        }
        db.VehicleEvents.Add(new VehicleEvent
        {
            VehicleId = vehicle.Id, BookingId = booking.Id, Type = req.Type, Odometer = req.Odometer, FuelLevel = req.FuelLevel, ReceivedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        return Results.Ok(new { result, bookingId = booking.Id });
    }
}
