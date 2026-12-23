using System.Net.Mail;

namespace RentalFleetDesk.Services;

public class MailSender
{
    private readonly string _host;
    private readonly int _port;
    private readonly bool _enableSsl;
    private readonly string _from;
    private readonly ILogger<MailSender> _logger;

    public MailSender(IConfiguration config, ILogger<MailSender> logger)
    {
        _host = config["Mail:Host"] ?? "localhost";
        _port = int.Parse(config["Mail:Port"] ?? "2525");
        _enableSsl = !bool.TryParse(config["Mail:EnableSsl"], out var enableSsl) || enableSsl;
        _from = config["Mail:From"] ?? "no-reply@coastline-rentals.test";
        _logger = logger;
    }

    public async Task<bool> SendAsync(int userId, string to, string subject, string body)
    {
        try
        {
            using var client = new SmtpClient(_host, _port) { EnableSsl = _enableSsl, Timeout = 5000 };
            await client.SendMailAsync(new MailMessage(_from, to, subject, body));
            return true;
        }
        catch (Exception ex) when (ex is SmtpException or System.Security.Authentication.AuthenticationException)
        {
            _logger.LogWarning("Mail delivery to user {UserId} failed: {Error}", userId, ex.GetType().Name);
            return false;
        }
    }
}
