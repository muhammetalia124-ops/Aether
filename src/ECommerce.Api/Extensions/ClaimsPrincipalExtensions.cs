using System.Security.Claims;

namespace ECommerce.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid UserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }

    public static bool IsAdmin(this ClaimsPrincipal principal) =>
        principal.IsInRole("admin");

    public static CurrentUserContext Current(this ClaimsPrincipal principal) =>
        new(UserId(principal), IsAdmin(principal));
}

public record CurrentUserContext(Guid UserId, bool IsAdmin);
