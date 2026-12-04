using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Accounts.Login;
using Presentkort.Shared.Persistence;

namespace Presentkort.Accounts;

public static class AccountsModule
{
    public const string TablePrefix = "accounts_";

    /// <summary>The account, login with BankID, the cookie session and the platform owner's policy.</summary>
    public static IServiceCollection AddAccounts(this IServiceCollection services)
    {
        services.AddModuleDbContext<AccountsDbContext>(TablePrefix);
        services.AddScoped<AccountRepository>();
        services.AddScoped<IAccounts, AccountsService>();
        services.AddScoped<BankIdAntiCorruptionLayer>();
        services.AddScoped<BankIdLogin>();

        services.AddOptions<PlatformOwnerOptions>()
            .BindConfiguration(PlatformOwnerOptions.Section)
            .Validate(o => !string.IsNullOrWhiteSpace(o.Password),
                $"{PlatformOwnerOptions.PasswordKey} is missing from the environment's settings.")
            .ValidateOnStart();

        services.AddAuthentication(Session.Scheme).AddCookie(Session.Scheme, cookie =>
        {
            cookie.Cookie.Name = Session.CookieName;
            cookie.Cookie.HttpOnly = true;
            cookie.Cookie.SameSite = SameSiteMode.Lax;
            cookie.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            cookie.LoginPath = Paths.Login;
            cookie.AccessDeniedPath = Paths.AccessDenied;
            cookie.ReturnUrlParameter = Paths.ReturnUrlParameter;
            cookie.ExpireTimeSpan = TimeSpan.FromHours(8);
            cookie.SlidingExpiration = true;
        });
        services.AddAuthorizationBuilder()
            .AddPolicy(PlatformOwnerRole.Policy, policy => policy.RequireAuthenticatedUser().RequireRole(PlatformOwnerRole.Role));
        services.AddCascadingAuthenticationState();
        return services;
    }

    /// <summary>Sends a logged-in account without an email address to the create-account page. Goes after authentication.</summary>
    public static IApplicationBuilder UseEmailGate(this IApplicationBuilder app) => app.UseMiddleware<EmailGate>();

    public static IEndpointRouteBuilder MapAccounts(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(Paths.BankIdReturn,
            (HttpContext http, BankIdLogin login, string? order, string? returnUrl) => login.ReturnAsync(http, order, returnUrl));
        return endpoints;
    }
}

internal sealed class AccountsDbContextFactory : IDesignTimeDbContextFactory<AccountsDbContext>
{
    public AccountsDbContext CreateDbContext(string[] args) =>
        PersistenceRegistration.CreateForDesignTime<AccountsDbContext>(AccountsModule.TablePrefix, (options, unitOfWork) => new(options, unitOfWork));
}
