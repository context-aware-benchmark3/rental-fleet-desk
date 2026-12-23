using System.Security.Claims;
using System.Text.RegularExpressions;
using RentalFleetDesk.Data;
using RentalFleetDesk.Services;

namespace RentalFleetDesk.Endpoints;

public record ProfileRequest(string FullName, string Phone, string Address);
public record PasswordRequest(string CurrentPassword, string NewPassword);

public static partial class ProfileEndpoints
{
    public static void MapProfileEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/profile", Get);
        api.MapPut("/profile", Update);
        api.MapPost("/profile/password", ChangePassword);
    }

    private static async Task<IResult> Get(ClaimsPrincipal principal, RentalDbContext db)
    {
        var user = await db.Users.FindAsync(principal.Id());
        return Results.Ok(new { user!.Id, user.Email, user.FullName, user.Phone, user.Address, user.Role });
    }

    private static async Task<IResult> Update(ProfileRequest req, ClaimsPrincipal principal, RentalDbContext db, ILoggerFactory logs)
    {
        var user = await db.Users.FindAsync(principal.Id());
        var phone = (req.Phone ?? "").Trim();
        var address = (req.Address ?? "").Trim();
        if (!PhonePattern().IsMatch(phone) || address.Length < 10)
        {
            logs.CreateLogger("RentalFleetDesk.Profile").LogWarning("Profile update rejected for {Email}: phone {Phone} address {Address}", user!.Email, phone, address);
            return Results.BadRequest(new { error = "Enter a phone number in international format and a full postal address" });
        }
        user!.FullName = string.IsNullOrWhiteSpace(req.FullName) ? user.FullName : req.FullName.Trim();
        user.Phone = phone;
        user.Address = address;
        await db.SaveChangesAsync();
        return Results.Ok(new { message = "Profile updated" });
    }

    private static async Task<IResult> ChangePassword(PasswordRequest req, ClaimsPrincipal principal, RentalDbContext db, AuditService audit)
    {
        var user = await db.Users.FindAsync(principal.Id());
        if (!Secrets.VerifyPassword(user!, req.CurrentPassword ?? ""))
        {
            return Results.BadRequest(new { error = "Current password is incorrect" });
        }
        if (string.IsNullOrWhiteSpace(req.NewPassword) || req.NewPassword.Length < 8)
        {
            return Results.BadRequest(new { error = "The new password must have at least 8 characters" });
        }
        user!.PasswordHash = Secrets.HashPassword(user, req.NewPassword);
        await db.SaveChangesAsync();
        audit.PasswordChanged(user.Id, user.Email, req.NewPassword, "profile");
        return Results.Ok(new { message = "Password changed" });
    }

    [GeneratedRegex(@"^\+[0-9][0-9 ]{7,18}$")]
    private static partial Regex PhonePattern();
}
