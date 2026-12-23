using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace RentalFleetDesk.Data;

public class RentalDbContext : DbContext
{
    private readonly IDataProtector _payments;

    public RentalDbContext(DbContextOptions<RentalDbContext> options, IDataProtectionProvider protection) : base(options)
    {
        _payments = protection.CreateProtector("RentalFleetDesk.Payments");
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<PasswordReset> PasswordResets => Set<PasswordReset>();
    public DbSet<PartnerKey> PartnerKeys => Set<PartnerKey>();
    public DbSet<VehicleEvent> VehicleEvents => Set<VehicleEvent>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Vehicle>().HasIndex(v => v.Plate).IsUnique();
        b.Entity<Vehicle>().Property(v => v.DailyRate).HasConversion<double>();
        b.Entity<Booking>().Property(x => x.DepositAmount).HasConversion<double>();
        b.Entity<Booking>().Property(x => x.DepositAuthorization).HasConversion(v => _payments.Protect(v!), v => _payments.Unprotect(v));
        b.Entity<PartnerKey>().HasIndex(k => k.KeyHash).IsUnique();
    }
}
