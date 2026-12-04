using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Presentkort.Accounts;
using Presentkort.Shared.Persistence;

namespace Presentkort.PaymentProvider;

/// <summary>
/// Receives the payment provider's messages. Each message id is processed once: the id is recorded in the same
/// transaction as the Accounts call, so a repeat, also a concurrent one, is acknowledged and changes nothing.
/// </summary>
internal sealed class ProviderMessageWebhook(
    PaymentProviderDbContext db,
    UnitOfWork unitOfWork,
    IAccounts accounts,
    TimeProvider time,
    ILogger<ProviderMessageWebhook> logger)
{
    private const string RecordOnce =
        $$"""
        INSERT INTO {{PaymentProviderDbContext.ProcessedMessageTable}} ("MessageId", "ProcessedAt")
        VALUES ({0}, {1})
        ON CONFLICT DO NOTHING
        """;

    public async Task<IResult> ReceiveAsync(HttpRequest request)
    {
        var ct = request.HttpContext.RequestAborted;
        if (await ReadAsync(request, ct) is not { } message)
        {
            return Results.BadRequest(new { error = "Not a message in the payment provider's format." });
        }

        await unitOfWork.RunAsync(async t =>
        {
            // A concurrent repeat waits here for the first to commit, then inserts nothing.
            var first = await db.Database.ExecuteSqlRawAsync(RecordOnce, [message.Id, time.GetUtcNow()], t) == 1;
            if (!first)
            {
                logger.LogInformation("Message {MessageId} was already processed", message.Id);
                return;
            }

            if (!await accounts.ApplyRecipientAccountOutcomeAsync(message.Reference, message.Outcome, t))
            {
                logger.LogInformation("Message {MessageId} changed no recipient account: unknown, older or already decided application", message.Id);
            }
        }, ct);
        return Results.Ok();
    }

    private static async Task<IncomingMessage?> ReadAsync(HttpRequest request, CancellationToken ct)
    {
        WireMessage? wire;
        try
        {
            wire = await JsonSerializer.DeserializeAsync<WireMessage>(request.Body, JsonSerializerOptions.Web, ct);
        }
        catch (JsonException)
        {
            return null;
        }

        RecipientAccountOutcome? outcome = wire?.Type switch
        {
            "recipient_account.opened" => RecipientAccountOutcome.Opened,
            "recipient_account.denied" => RecipientAccountOutcome.Denied,
            "recipient_account.cancelled" => RecipientAccountOutcome.Cancelled,
            _ => null,
        };
        return wire is { Id: { } id, Reference: { Length: > 0 and <= 100 } reference } && id != Guid.Empty && outcome is { } o
            ? new IncomingMessage(id, reference, o)
            : null;
    }

    /// <summary>The payment provider's message format.</summary>
    private sealed record WireMessage(Guid? Id, string? Type, string? Reference, DateTimeOffset? Created);

    private sealed record IncomingMessage(Guid Id, string Reference, RecipientAccountOutcome Outcome);
}
