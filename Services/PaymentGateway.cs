using System.Security.Cryptography;

namespace RentalFleetDesk.Services;

public class PaymentGateway
{
    public string AuthorizeDeposit(string cardNumber, string cardExpiry, decimal amount)
    {
        var digits = new string(cardNumber.Where(char.IsDigit).ToArray());
        if (digits.Length < 13 || digits.Length > 19 || !PassesLuhn(digits))
        {
            throw new InvalidOperationException("Card number was declined by the payment gateway");
        }
        if (!DateOnly.TryParseExact("01/" + cardExpiry, "dd/MM/yy", out var expiry) || expiry.AddMonths(1) <= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new InvalidOperationException("Card has expired");
        }
        if (amount <= 0)
        {
            throw new InvalidOperationException("Deposit amount must be positive");
        }
        return "auth_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(6)).ToLowerInvariant();
    }

    public bool RefundDeposit(string authorization, decimal amount) => authorization.StartsWith("auth_") && amount > 0;

    private static bool PassesLuhn(string digits)
    {
        var sum = 0;
        var alternate = false;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var n = digits[i] - '0';
            if (alternate)
            {
                n *= 2;
                if (n > 9) n -= 9;
            }
            sum += n;
            alternate = !alternate;
        }
        return sum % 10 == 0;
    }
}
