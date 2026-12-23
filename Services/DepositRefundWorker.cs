using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using RentalFleetDesk.Data;

namespace RentalFleetDesk.Services;

public class RefundQueue
{
    private readonly Channel<int> _channel = Channel.CreateUnbounded<int>();

    public ValueTask EnqueueAsync(int bookingId) => _channel.Writer.WriteAsync(bookingId);

    public IAsyncEnumerable<int> ReadAllAsync(CancellationToken token) => _channel.Reader.ReadAllAsync(token);
}

public class DepositRefundWorker : BackgroundService
{
    private readonly RefundQueue _queue;
    private readonly IServiceScopeFactory _scopes;
    private readonly PaymentGateway _gateway;

    public DepositRefundWorker(RefundQueue queue, IServiceScopeFactory scopes, PaymentGateway gateway)
    {
        _queue = queue;
        _scopes = scopes;
        _gateway = gateway;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var bookingId in _queue.ReadAllAsync(stoppingToken))
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<RentalDbContext>();
            var booking = await db.Bookings.Include(b => b.Customer).FirstOrDefaultAsync(b => b.Id == bookingId, stoppingToken);
            if (booking?.Customer == null || booking.DepositStatus != "held" || booking.DepositAuthorization == null)
            {
                continue;
            }
            var customer = booking.Customer;
            Console.WriteLine($"Refunding deposit {booking.DepositAmount:F2} GBP to {customer.FullName} <{customer.Email}> {customer.Phone} via {booking.DepositAuthorization}");
            booking.DepositStatus = _gateway.RefundDeposit(booking.DepositAuthorization, booking.DepositAmount) ? "refunded" : "refund_failed";
            await db.SaveChangesAsync(stoppingToken);
        }
    }
}
