using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Presentkort.Shared.Configuration;

namespace Presentkort.Shared.Polling;

/// <summary>
/// One pass of a module's deadline or delivery work (ADR-004). The handler claims each row it handles with a
/// conditional UPDATE or <c>FOR UPDATE SKIP LOCKED</c> and handles it in its own transaction, so that two pollers
/// running at once never handle the same row.
/// </summary>
public interface IPollerHandler
{
    /// <param name="now">The pass's now from the injected <see cref="TimeProvider"/>; every deadline or race query takes it as a parameter, never the database's clock.</param>
    Task RunAsync(DateTimeOffset now, CancellationToken ct);
}

public static class PollerRegistration
{
    /// <summary>The poller that runs every registered handler when the app has started and then every <c>Settings:PollerInterval</c>.</summary>
    public static IServiceCollection AddPoller(this IServiceCollection services)
    {
        services.AddSingleton<Poller>();
        services.AddHostedService(sp => sp.GetRequiredService<Poller>());
        return services;
    }

    /// <summary>Registers a module's handler, run in its own scope on every pass.</summary>
    public static IServiceCollection AddPollerHandler<THandler>(this IServiceCollection services)
        where THandler : class, IPollerHandler
    {
        services.AddScoped<THandler>();
        services.AddSingleton(new PollerHandlerRegistration(typeof(THandler)));
        return services;
    }
}

internal sealed record PollerHandlerRegistration(Type HandlerType);

/// <summary>
/// Waits in real time between passes; the handlers read now from the injected <see cref="TimeProvider"/>. A handler's
/// failure is logged and does not stop the others.
/// </summary>
internal sealed class Poller(
    IServiceScopeFactory scopes,
    IEnumerable<PollerHandlerRegistration> handlers,
    TimeProvider time,
    IOptions<AppSettings> settings,
    IHostApplicationLifetime lifetime,
    ILogger<Poller> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // The first pass waits for the web server, so that a handler calling the app's own endpoints reaches them.
        var started = new TaskCompletionSource();
        using (lifetime.ApplicationStarted.Register(() => started.TrySetResult()))
        using (stoppingToken.Register(() => started.TrySetCanceled()))
        {
            try
            {
                await started.Task;
            }
            catch (TaskCanceledException)
            {
                return;
            }
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunPassAsync(stoppingToken);
            try
            {
                await Task.Delay(settings.Value.PollerInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Runs every handler once. The test suite calls it to run a pass without waiting for the interval.</summary>
    internal async Task RunPassAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        foreach (var registration in handlers)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var handler = (IPollerHandler)scope.ServiceProvider.GetRequiredService(registration.HandlerType);
                await handler.RunAsync(now, ct);
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                logger.LogError(e, "Poller handler {Handler} failed", registration.HandlerType.Name);
            }
        }
    }
}
