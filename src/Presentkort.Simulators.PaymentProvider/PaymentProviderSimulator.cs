using Microsoft.EntityFrameworkCore;
using Presentkort.Shared.Persistence;

namespace Presentkort.Simulators.PaymentProvider;

internal sealed class PaymentProviderSimulator(PaymentProviderSimulatorDbContext db, UnitOfWork unitOfWork, TimeProvider time)
    : IPaymentProviderSimulator
{
    public const string ApplicationPagePath = "/simulator/payment-provider/recipient-account";
    public const string MessagesPagePath = "/simulator/payment-provider/messages";

    public async Task<RecipientAccountApplicationStarted> StartRecipientAccountApplicationAsync(
        string applicantName, string returnUrl, CancellationToken ct = default)
    {
        var application = new RecipientAccountApplication
        {
            Reference = Guid.NewGuid(),
            ApplicantName = applicantName,
            ReturnUrl = returnUrl,
            CreatedAt = time.GetUtcNow(),
        };
        await unitOfWork.RunAsync(async t =>
        {
            db.RecipientAccountApplications.Add(application);
            await db.SaveChangesAsync(t);
        }, ct);
        return new RecipientAccountApplicationStarted(
            application.Reference.ToString(), $"{ApplicationPagePath}?application={application.Reference}");
    }

    public Task<RecipientAccountApplication?> FindApplicationAsync(Guid reference, CancellationToken ct) =>
        db.RecipientAccountApplications.AsNoTracking().SingleOrDefaultAsync(a => a.Reference == reference, ct);

    /// <summary>
    /// Saves the tester's choice on an open application and queues its message. Returns false when the application
    /// already has an outcome: a second choice is refused.
    /// </summary>
    public Task<bool> CompleteApplicationAsync(
        Guid reference, RecipientAccountApplicationOutcome outcome, string? bankAccount, CancellationToken ct) =>
        unitOfWork.RunAsync(async t =>
        {
            var chosen = await db.RecipientAccountApplications
                .Where(a => a.Reference == reference && a.Outcome == null)
                .ExecuteUpdateAsync(a => a
                    .SetProperty(x => x.Outcome, outcome)
                    .SetProperty(x => x.BankAccount, bankAccount), t);
            if (chosen == 0)
            {
                return false;
            }

            db.Messages.Add(new ProviderMessage
            {
                Id = Guid.NewGuid(),
                Type = outcome switch
                {
                    RecipientAccountApplicationOutcome.Opened => ProviderMessageType.RecipientAccountOpened,
                    RecipientAccountApplicationOutcome.Denied => ProviderMessageType.RecipientAccountDenied,
                    _ => ProviderMessageType.RecipientAccountCancelled,
                },
                Reference = reference.ToString(),
                CreatedAt = time.GetUtcNow(),
            });
            await db.SaveChangesAsync(t);
            return true;
        }, ct);

    /// <summary>Every message, newest first, or only those of one category.</summary>
    public async Task<IReadOnlyList<ProviderMessage>> ListMessagesAsync(ProviderMessageCategory? category, CancellationToken ct)
    {
        var messages = await db.Messages.AsNoTracking()
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .ToListAsync(ct);
        return category is null ? messages : messages.Where(m => m.Type.Category() == category).ToList();
    }

    /// <summary>Queues exactly the same message, with the same id, for another delivery.</summary>
    public Task SendAgainAsync(Guid messageId, CancellationToken ct) =>
        unitOfWork.RunAsync(t => db.Messages
            .Where(m => m.Id == messageId)
            .ExecuteUpdateAsync(m => m.SetProperty(x => x.Status, ProviderMessageStatus.Queued), t), ct);
}
