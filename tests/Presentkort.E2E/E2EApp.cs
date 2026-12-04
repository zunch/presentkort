using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Tests.TestHost;

namespace Presentkort.E2E;

/// <summary>
/// The app on Kestrel against its own empty database, so that a real browser reaches it, and browser contexts
/// 360 px wide unless stated otherwise.
/// </summary>
public sealed class E2EApp : IAsyncDisposable
{
    private readonly List<IBrowserContext> _contexts = [];
    private readonly IBrowser _browser;

    private E2EApp(PresentkortApp app, IBrowser browser, string url)
    {
        App = app;
        _browser = browser;
        Url = url;
    }

    public PresentkortApp App { get; }

    public string Url { get; }

    /// <summary>
    /// Starts the app with the poller every second, so that the payment provider simulator's messages travel over HTTP
    /// to the app's own webhook while a test waits for the page. A test's <paramref name="settings"/> are added to the
    /// environment's, and its <paramref name="services"/> replace the app's, such as a fixed clock.
    /// </summary>
    public static async Task<E2EApp> StartAsync(
        PostgresContainer postgres, BrowserFixture browser,
        IReadOnlyDictionary<string, string?>? settings = null, Action<IServiceCollection>? services = null)
    {
        var port = FreePort();
        var environment = new Dictionary<string, string?>
        {
            ["PaymentProviderSimulator:WebhookUrl"] = $"http://localhost:{port}/payment-provider/webhook",
            ["Settings:PollerInterval"] = "00:00:01",
        };
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            environment[key] = value;
        }

        var app = new PresentkortApp(await postgres.NewDatabaseAsync(), environment, services)
        {
            InMemoryWebhook = false,
        };
        app.UseKestrel(port);
        app.StartServer();
        return new E2EApp(app, browser.Browser, $"http://localhost:{port}");
    }

    /// <summary>A new browser with its own cookies, like another tester.</summary>
    public async Task<IPage> NewPageAsync(int width = 360)
    {
        var context = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = Url,
            ViewportSize = new ViewportSize { Width = width, Height = 800 },
            Locale = "sv-SE",
        });
        _contexts.Add(context);
        return await context.NewPageAsync();
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var context in _contexts)
        {
            await context.DisposeAsync();
        }

        await App.DisposeAsync();
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
