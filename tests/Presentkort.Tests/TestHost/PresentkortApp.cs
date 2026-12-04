using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Presentkort.Accounts;
using Presentkort.Simulators.PaymentProvider;

namespace Presentkort.Tests.TestHost;

/// <summary>
/// The app against its own database, with the environment's settings set by the test. A setting with the value
/// null is removed from the environment. The app also has a test page that requires the platform owner role, the
/// payment provider simulator's webhook calls pass through <see cref="Webhook"/>, and every log line is kept in
/// <see cref="Logs"/>. The poller waits an hour between passes unless the test sets <c>Settings:PollerInterval</c>.
/// </summary>
public sealed class PresentkortApp(
    string connectionString,
    IReadOnlyDictionary<string, string?>? overrides = null,
    Action<IServiceCollection>? services = null)
    : WebApplicationFactory<Program>
{
    public const string PlatformOwnerPassword = "correct-password-in-test";
    public const string PlatformOwnerTestPage = "/test/platform-owner";

    public string ConnectionString { get; } = connectionString;

    /// <summary>
    /// Whether the simulator's webhook calls go to the in-memory test server, which the integration suite's
    /// address <c>http://localhost/...</c> cannot reach otherwise. The E2E suite on Kestrel sets it to false.
    /// </summary>
    public bool InMemoryWebhook { get; init; } = true;

    public WebhookProbe Webhook { get; } = new();

    public ConcurrentQueue<string> Logs { get; } = new();

    public static Dictionary<string, string?> DefaultSettings(string connectionString) => new()
    {
        ["ConnectionStrings:Presentkort"] = connectionString,
        ["Settings:ComplaintPeriod"] = "00:10:00",
        ["Settings:ReminderLeadTime"] = "00:02:00",
        ["PlatformOwner:Password"] = PlatformOwnerPassword,
        ["PaymentProviderSimulator:WebhookUrl"] = "http://localhost/payment-provider/webhook",
        ["Settings:PollerInterval"] = "01:00:00",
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
        builder.ConfigureLogging(logging => logging.AddProvider(new CapturingLoggerProvider(Logs)));
        builder.ConfigureServices(s =>
        {
            s.AddSingleton<IStartupFilter, PlatformOwnerTestPageFilter>();
            var webhook = s.AddHttpClient(PaymentProviderSimulatorModule.WebhookClient)
                .AddHttpMessageHandler(() => new WebhookProbeHandler(Webhook));
            if (InMemoryWebhook)
            {
                webhook.ConfigurePrimaryHttpMessageHandler(() => Server.CreateHandler());
            }
        });

        // After the app's own registrations, so that a test's registration replaces the app's.
        builder.ConfigureTestServices(s => services?.Invoke(s));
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

    /// <summary>The simulator's webhook calls as the platform answered them, and a failure the test can switch on.</summary>
    public sealed class WebhookProbe
    {
        /// <summary>While set, every webhook call gets this status without reaching the platform.</summary>
        public HttpStatusCode? Failure { get; set; }

        /// <summary>Added before every webhook call, so that concurrent passes overlap.</summary>
        public TimeSpan Delay { get; set; }

        /// <summary>The body of every call that reached the platform, with the platform's status.</summary>
        public ConcurrentQueue<(string Body, HttpStatusCode Status)> Calls { get; } = new();
    }

    private sealed class WebhookProbeHandler(WebhookProbe probe) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            await Task.Delay(probe.Delay, ct);
            if (probe.Failure is { } failure)
            {
                return new HttpResponseMessage(failure);
            }

            var body = await request.Content!.ReadAsStringAsync(ct);
            var response = await base.SendAsync(request, ct);
            probe.Calls.Enqueue((body, response.StatusCode));
            return response;
        }
    }

    private sealed class CapturingLoggerProvider(ConcurrentQueue<string> logs) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, logs);

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(string category, ConcurrentQueue<string> logs) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                logs.Enqueue($"{logLevel} {category}: {formatter(state, exception)} {exception}");
        }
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
