using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Presentkort.Shared.Persistence;
using Presentkort.Shared.Polling;

namespace Presentkort.Simulators.PaymentProvider;

/// <summary>
/// Delivers the queued messages to the platform's webhook, one message per transaction. The row stays locked while it
/// is posted, so a second poller skips it; a message the webhook does not acknowledge stays queued for the next pass.
/// </summary>
internal sealed class ProviderMessageDelivery(
    PaymentProviderSimulatorDbContext db,
    UnitOfWork unitOfWork,
    IHttpClientFactory httpClients,
    IOptions<PaymentProviderSimulatorOptions> options,
    ILogger<ProviderMessageDelivery> logger) : IPollerHandler
{
    private const string ClaimNext =
        $"""
        SELECT * FROM {PaymentProviderSimulatorDbContext.MessageTable}
        WHERE "Status" = @queued AND NOT ("Id" = ANY(@tried))
        ORDER BY "CreatedAt"
        LIMIT 1
        FOR UPDATE SKIP LOCKED
        """;

    public async Task RunAsync(DateTimeOffset now, CancellationToken ct)
    {
        var tried = new List<Guid>();
        while (await unitOfWork.RunAsync(t => DeliverNextAsync(tried, now, t), ct) is { } id)
        {
            tried.Add(id);
        }
    }

    /// <summary>Claims and posts the oldest queued message not yet tried in this pass; null when none is left.</summary>
    private async Task<Guid?> DeliverNextAsync(List<Guid> tried, DateTimeOffset now, CancellationToken ct)
    {
        var claimed = await db.Messages
            .FromSqlRaw(ClaimNext,
                new NpgsqlParameter("queued", nameof(ProviderMessageStatus.Queued)),
                new NpgsqlParameter("tried", tried.ToArray()))
            .ToListAsync(ct);
        if (claimed.SingleOrDefault() is not { } message)
        {
            return null;
        }

        if (await PostAsync(message, ct))
        {
            message.Status = ProviderMessageStatus.Delivered;
            message.DeliveryCount++;
            message.LastDeliveredAt = now;
            await db.SaveChangesAsync(ct);
        }

        return message.Id;
    }

    private async Task<bool> PostAsync(ProviderMessage message, CancellationToken ct)
    {
        var body = new
        {
            id = message.Id,
            type = message.Type.WireName(),
            reference = message.Reference,
            created = message.CreatedAt,
        };
        try
        {
            using var response = await httpClients.CreateClient(PaymentProviderSimulatorModule.WebhookClient)
                .PostAsJsonAsync(options.Value.WebhookUri, body, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("The webhook answered {Status} to message {MessageId}; it stays queued", (int)response.StatusCode, message.Id);
            }

            return response.IsSuccessStatusCode;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(e, "The webhook could not be reached for message {MessageId}; it stays queued", message.Id);
            return false;
        }
    }
}
