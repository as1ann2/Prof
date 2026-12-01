using System.Security.Claims;

namespace ToirProfAPI.Services;

public static class UserExtensions
{
    public static int? GetWorkshopId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirst("WorkshopId")?.Value, out var id) ? id : null;
}