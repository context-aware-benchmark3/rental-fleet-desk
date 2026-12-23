using Microsoft.EntityFrameworkCore;
using RentalFleetDesk.Data;
using RentalFleetDesk.Services;

namespace RentalFleetDesk.Endpoints;

public record PartnerRequest(string Partner);

public static class PartnerEndpoints
{
    public static void MapPartnerEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/partners", List);
        admin.MapPost("/partners", Issue);
    }

    private static async Task<IResult> List(RentalDbContext db)
    {
        var keys = await db.PartnerKeys.OrderByDescending(k => k.Id).ToListAsync();
        return Results.Ok(keys.Select(k => new { k.Id, k.Partner, k.Prefix, k.CreatedAt }));
    }

    private static async Task<IResult> Issue(PartnerRequest req, RentalDbContext db, ILoggerFactory logs)
    {
        var partner = (req.Partner ?? "").Trim();
        if (partner.Length < 3)
        {
            return Results.BadRequest(new { error = "Enter the partner name" });
        }
        var key = Secrets.ApiKey();
        var record = new PartnerKey { Partner = partner, Prefix = key[..8], KeyHash = Secrets.Sha256(key), CreatedAt = DateTime.UtcNow };
        db.PartnerKeys.Add(record);
        await db.SaveChangesAsync();
        logs.CreateLogger("RentalFleetDesk.Partners").LogInformation("Telematics key issued for {Partner}: {ApiKey}", partner, key);
        return Results.Ok(new { record.Id, record.Partner, key });
    }
}
