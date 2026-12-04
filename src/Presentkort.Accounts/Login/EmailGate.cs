using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Http;
using Presentkort.Shared.Layout;

namespace Presentkort.Accounts.Login;

/// <summary>
/// Holds a logged-in account without an email address on the create-account page: every app page not marked
/// <see cref="AvailableWithoutEmailAttribute"/> redirects there, with the page as the return address.
/// </summary>
internal sealed class EmailGate(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext http)
    {
        if (Session.IsMissingEmail(http.User)
            && http.GetEndpoint()?.Metadata.GetMetadata<ComponentTypeMetadata>() is { } page
            && !Attribute.IsDefined(page.Type, typeof(AvailableWithoutEmailAttribute)))
        {
            var returnUrl = Paths.ReturnUrl(http.Request.Path + http.Request.QueryString);
            http.Response.Redirect(Paths.WithReturnUrl(Paths.CreateAccount, returnUrl));
            return Task.CompletedTask;
        }

        return next(http);
    }
}
