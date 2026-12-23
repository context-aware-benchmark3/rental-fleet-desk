namespace RentalFleetDesk.Services;

public class AuditService
{
    private readonly string _path;
    private readonly object _sync = new();

    public AuditService(IConfiguration config)
    {
        var directory = config["Logs:Directory"] ?? "logs";
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "audit.log");
    }

    public void PasswordChanged(int actorId, string email, string newPassword, string channel)
    {
        lock (_sync)
        {
            File.AppendAllText(_path, $"{Stamp()} password_changed actor={actorId} user={email} new={newPassword} via={channel}{Environment.NewLine}");
        }
    }

    public void DepositCaptured(int agentId, int bookingId, string customerEmail, string cardNumber, string cardExpiry, decimal amount)
    {
        lock (_sync)
        {
            File.AppendAllText(_path, $"{Stamp()} deposit_captured agent={agentId} booking={bookingId} customer={customerEmail} card={cardNumber} expiry={cardExpiry} amount={amount:F2}{Environment.NewLine}");
        }
    }

    public void BookingClosed(int agentId, int bookingId)
    {
        lock (_sync)
        {
            File.AppendAllText(_path, $"{Stamp()} booking_closed agent={agentId} booking={bookingId}{Environment.NewLine}");
        }
    }

    private static string Stamp() => DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
}
