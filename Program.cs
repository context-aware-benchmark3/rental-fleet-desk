using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using RentalFleetDesk.Data;
using RentalFleetDesk.Endpoints;
using RentalFleetDesk.Middleware;
using RentalFleetDesk.Services;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.WebHost.UseUrls(config["Hosting:Url"]!);

Directory.CreateDirectory("App_Data");

builder.Logging.ClearProviders();
builder.Logging.AddProvider(new AppLoggerProvider(config["Logs:Directory"] ?? "logs"));

builder.Services.AddDbContext<RentalDbContext>(o => o.UseSqlite(config.GetConnectionString("Rentals")));
builder.Services.AddSingleton<AuditService>();
builder.Services.AddSingleton<PaymentGateway>();
builder.Services.AddSingleton<RefundQueue>();
builder.Services.AddSingleton<MailSender>();
builder.Services.AddHostedService<DepositRefundWorker>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = "cr_session";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.Events.OnRedirectToLogin = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("CounterStaff", p => p.RequireRole("agent", "admin"));
    o.AddPolicy("AdminOnly", p => p.RequireRole("admin"));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RentalDbContext>();
    db.Database.EnsureDeleted();
    db.Database.EnsureCreated();
    Seeder.Run(db);
}

app.UseMiddleware<RequestLoggingMiddleware>();
app.UseWhen(ctx => ctx.Request.Path.StartsWithSegments("/api/v1"), branch => branch.UseMiddleware<TelematicsBodyLoggingMiddleware>());

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect("/login.html"));
app.MapAuthEndpoints();

var api = app.MapGroup("/api").RequireAuthorization();
api.MapGet("/me", AuthEndpoints.Me);
api.MapBookingEndpoints();
api.MapProfileEndpoints();

var counter = app.MapGroup("/api/counter").RequireAuthorization("CounterStaff");
counter.MapCounterEndpoints();

var admin = app.MapGroup("/api/admin").RequireAuthorization("AdminOnly");
admin.MapPartnerEndpoints();

app.MapTelematicsEndpoints();

app.Run();
