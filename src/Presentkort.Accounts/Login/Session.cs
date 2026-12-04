using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;

namespace Presentkort.Accounts.Login;

/// <summary>The logged-in session as a cookie: the account's id and name, and whether the role or the email address is missing.</summary>
internal static class Session
{
    public const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;
    public const string CookieName = "presentkort.session";
    public const string MissingEmailClaim = "presentkort:missing_email";

    public static Guid? AccountId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true
        && Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : null;

    public static bool HasPlatformOwnerRole(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && user.IsInRole(PlatformOwnerRole.Role);

    public static bool IsMissingEmail(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && user.HasClaim(c => c.Type == MissingEmailClaim);

    /// <summary>Issues the session cookie, and issues it again when the email address or the role changes.</summary>
    public static Task SignInAsync(HttpContext http, Account account, bool platformOwnerRole) =>
        http.SignInAsync(Scheme, CreatePrincipal(account, platformOwnerRole), new AuthenticationProperties { IsPersistent = false });

    public static ClaimsPrincipal CreatePrincipal(Account account, bool platformOwnerRole)
    {
        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new(ClaimTypes.Name, account.Name),
        ];
        if (account.Email is null)
        {
            claims.Add(new Claim(MissingEmailClaim, "true"));
        }

        if (platformOwnerRole)
        {
            claims.Add(new Claim(ClaimTypes.Role, PlatformOwnerRole.Role));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme));
    }

    public static Task SignOutAsync(HttpContext http) => http.SignOutAsync(Scheme);
}
