using Microsoft.AspNetCore.Http;

namespace Nosu.Modules.Identity.Presentation;

public static class RefreshTokenCookie
{
    public const string Name = "nosu_rt";
    public const string Path = "/api/v1/auth";

    public static void Append(HttpResponse response, string token, DateTimeOffset expiresAt)
    {
        ArgumentNullException.ThrowIfNull(response);
        response.Cookies.Append(
            Name,
            token,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = Path,
                Expires = expiresAt,
                IsEssential = true,
            });
    }

    public static void Delete(HttpResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        response.Cookies.Delete(
            Name,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = Path,
                IsEssential = true,
            });
    }
}
