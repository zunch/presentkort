using Microsoft.AspNetCore.Http;

namespace Presentkort.Accounts.Login;

/// <summary>
/// The two halves of the login: the start from the login page and the return from BankID. The order is bound to the
/// browser with a short-lived cookie, so that a return only logs in the browser that started the identification.
/// </summary>
internal sealed class BankIdLogin(BankIdAntiCorruptionLayer bankId, AccountRepository repository)
{
    private const string OrderCookie = "presentkort.bankid_order";

    public async Task<string> StartAsync(HttpContext http, string returnUrl)
    {
        var callback = Paths.WithReturnUrl(Paths.BankIdReturn, returnUrl);
        var start = await bankId.StartAsync(callback, http.RequestAborted);
        http.Response.Cookies.Append(OrderCookie, start.OrderReference, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = http.Request.IsHttps,
            MaxAge = TimeSpan.FromMinutes(15),
        });
        return start.Url;
    }

    public async Task<IResult> ReturnAsync(HttpContext http, string? order, string? returnUrl)
    {
        var target = Paths.ReturnUrl(returnUrl);
        var startedInThisBrowser = http.Request.Cookies[OrderCookie];
        http.Response.Cookies.Delete(OrderCookie);

        var identity = order is not null && order == startedInThisBrowser
            ? await bankId.CollectAsync(order, http.RequestAborted)
            : null;
        if (identity is null)
        {
            return Results.Redirect(Paths.LoginAfterFailure(target));
        }

        var account = await repository.FindOrCreateAsync(identity.PersonalIdentityNumber, identity.Name, http.RequestAborted);
        await Session.SignInAsync(http, account, platformOwnerRole: false);
        return Results.Redirect(account.Email is null ? Paths.WithReturnUrl(Paths.CreateAccount, target) : target);
    }
}
