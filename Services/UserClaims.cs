using System.Security.Claims;

namespace RentalFleetDesk.Services;

public static class UserClaims
{
    public static int Id(this ClaimsPrincipal user) => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static string Role(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Role) ?? "customer";
}
