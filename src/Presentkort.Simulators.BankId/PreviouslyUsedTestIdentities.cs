using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;

namespace Presentkort.Simulators.BankId;

/// <summary>
/// Test identities used in this browser, kept in the simulator's own protected cookie so that no other browser
/// sees them (NFR Security: a personal identity number is never shown to other accounts).
/// </summary>
internal sealed class PreviouslyUsedTestIdentities(IDataProtectionProvider dataProtection)
{
    private const string Cookie = "bankid_simulator.identities";
    private const int Max = 10;
    private readonly IDataProtector _protector = dataProtection.CreateProtector("Presentkort.Simulators.BankId.Identities");

    public IReadOnlyList<TestIdentity> Read(HttpContext http)
    {
        if (!http.Request.Cookies.TryGetValue(Cookie, out var value))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<TestIdentity>>(_protector.Unprotect(value)) ?? [];
        }
        catch (Exception e) when (e is System.Security.Cryptography.CryptographicException or JsonException)
        {
            return [];
        }
    }

    public void Save(HttpContext http, TestIdentity identity)
    {
        var list = Read(http)
            .Where(i => i.PersonalIdentityNumber != identity.PersonalIdentityNumber)
            .Prepend(identity)
            .Take(Max)
            .ToList();
        http.Response.Cookies.Append(Cookie, _protector.Protect(JsonSerializer.Serialize(list)), new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = http.Request.IsHttps,
            MaxAge = TimeSpan.FromDays(90),
        });
    }
}
