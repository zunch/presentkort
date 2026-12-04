using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Presentkort.Accounts;

namespace Presentkort.Tests.TestHost;

/// <summary>
/// The app against its own database, with the environment's settings set by the test. A setting with the value
/// null is removed from the environment. The app also has a test page that requires the platform owner role.
/// </summary>
public sealed class PresentkortApp(string connectionString, IReadOnlyDictionary<string, string?>? overrides = null)
    : WebApplicationFactory<Program>
{
    public const string PlatformOwnerPassword = "correct-password-in-test";
    public const string PlatformOwnerTestPage = "/test/platform-owner";

    public string ConnectionString { get; } = connectionString;

    public static Dictionary<string, string?> DefaultSettings(string connectionString) => new()
    {
        ["ConnectionStrings:Presentkort"] = connectionString,
        ["Settings:ComplaintPeriod"] = "00:10:00",
        ["Settings:ReminderLeadTime"] = "00:02:00",
        ["PlatformOwner:Password"] = PlatformOwnerPassword,
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var settings = DefaultSettings(ConnectionString);
        foreach (var (key, value) in overrides ?? new Dictionary<string, string?>())
        {
            settings[key] = value;
        }

        // Development serves the static files (CSS) in the test host. The environment's settings are only the
        // test's, so that a removed setting is really missing.
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration(config =>
        {
            config.Sources.Clear();
            config.AddInMemoryCollection(settings.Where(s => s.Value is not null));
        });
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, PlatformOwnerTestPageFilter>());
    }

    public async Task<long> CountAccountsAsync(string personalIdentityNumber) =>
        await ScalarAsync<long>("SELECT count(*) FROM accounts_account WHERE \"PersonalIdentityNumber\" = @p", personalIdentityNumber);

    public async Task<Guid?> AccountIdAsync(string personalIdentityNumber) =>
        await ScalarAsync<Guid?>("SELECT \"Id\" FROM accounts_account WHERE \"PersonalIdentityNumber\" = @p", personalIdentityNumber);

    public async Task<T> ScalarAsync<T>(string sql, object? p = null)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        if (p is not null)
        {
            command.Parameters.AddWithValue("p", p);
        }

        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull ? default! : (T)result;
    }

    /// <summary>A page only the platform owner role reaches, like a real platform owner page in later stories.</summary>
    private sealed class PlatformOwnerTestPageFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.UseWhen(http => http.Request.Path == PlatformOwnerTestPage, page =>
            {
                page.UseRouting();
                page.UseAuthentication();
                page.UseAuthorization();
                page.UseEndpoints(endpoints => endpoints
                    .MapGet(PlatformOwnerTestPage, () => Results.Content("<h1>Plattformsägarens testsida</h1>", "text/html; charset=utf-8"))
                    .RequireAuthorization(new AuthorizeAttribute { Policy = PlatformOwnerRole.Policy }));
            });
            next(app);
        };
    }
}
