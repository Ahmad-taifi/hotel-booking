using System.Security.Claims;

namespace Hotel.Web.Helpers;

public static class ClaimsExtensions
{
    public static int? GetClientId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(raw, out int id) ? id : null;
    }
}
