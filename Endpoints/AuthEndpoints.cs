using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using RentalFleetDesk.Data;
using RentalFleetDesk.Services;

namespace RentalFleetDesk.Endpoints;

public record LoginRequest(string Email, string Password);
public record ForgotRequest(string Email);
public record ResetRequest(string Email, string Code, string NewPassword);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/auth");
        auth.MapPost("/login", Login);
        auth.MapPost("/logout", Logout);
        auth.MapPost("/forgot", Forgot);
        auth.MapPost("/reset", Reset);
    }

    private static async Task<IResult> Login(LoginRequest req, HttpContext http, RentalDbContext db, ILoggerFactory logs)
    {
        var email = (req.Email ?? "").Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null || !Secrets.VerifyPassword(user, req.Password ?? ""))
        {
            return Results.Json(new { error = "Email or password is incorrect" }, statusCode: 401);
        }
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        logs.CreateLogger("RentalFleetDesk.Auth").LogInformation("User {Email} signed in as {Role} from {Ip}", user.Email, user.Role, http.Connection.RemoteIpAddress);
        return Results.Ok(new { user.Id, user.FullName, user.Role });
    }

    private static async Task Logout(HttpContext http)
    {
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private static async Task<IResult> Forgot(ForgotRequest req, RentalDbContext db, MailSender mail)
    {
        var email = (req.Email ?? "").Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user != null)
        {
            var code = Secrets.NumericCode(6);
            db.PasswordResets.Add(new PasswordReset { UserId = user.Id, CodeHash = Secrets.Sha256(code), ExpiresAt = DateTime.UtcNow.AddMinutes(20) });
            await db.SaveChangesAsync();
            Console.WriteLine("Password reset code for " + user.Email + ": " + code);
            await mail.SendAsync(user.Id, user.Email, "Your Coastline Rentals reset code", $"Hello {user.FullName},\n\nYour password reset code is {code}. It expires in 20 minutes.\n\nCoastline Rentals");
        }
        return Results.Ok(new { message = "If the email is registered, a reset code has been sent." });
    }

    private static async Task<IResult> Reset(ResetRequest req, RentalDbContext db, AuditService audit)
    {
        var email = (req.Email ?? "").Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null || string.IsNullOrWhiteSpace(req.NewPassword) || req.NewPassword.Length < 8)
        {
            return Results.BadRequest(new { error = "The reset request is not valid" });
        }
        var hash = Secrets.Sha256((req.Code ?? "").Trim());
        var reset = await db.PasswordResets
            .Where(r => r.UserId == user.Id && !r.Used && r.CodeHash == hash)
            .OrderByDescending(r => r.Id)
            .FirstOrDefaultAsync();
        if (reset == null || reset.ExpiresAt < DateTime.UtcNow)
        {
            return Results.BadRequest(new { error = "The reset code is invalid or has expired" });
        }
        reset.Used = true;
        user.PasswordHash = Secrets.HashPassword(user, req.NewPassword);
        await db.SaveChangesAsync();
        audit.PasswordChanged(user.Id, user.Email, req.NewPassword, "reset");
        return Results.Ok(new { message = "Password updated. You can sign in now." });
    }

    public static async Task<IResult> Me(ClaimsPrincipal principal, RentalDbContext db)
    {
        var user = await db.Users.FindAsync(principal.Id());
        return user == null ? Results.Unauthorized() : Results.Ok(new { user.Id, user.FullName, user.Email, user.Role });
    }
}
