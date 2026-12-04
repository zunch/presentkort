using Microsoft.EntityFrameworkCore;
using Presentkort.Accounts;
using Presentkort.Shared.Persistence;
using Presentkort.Simulators.PaymentProvider;

namespace Presentkort.PaymentProvider;

internal sealed class PaymentProviderAntiCorruptionLayer(
    IPaymentProviderSimulator simulator,
    IAccounts accounts,
    PaymentProviderDbContext db,
    UnitOfWork unitOfWork) : IPaymentProvider
{
    public Task<string> StartRecipientAccountApplicationAsync(Guid accountId, string applicantName, string returnUrl, CancellationToken ct = default) =>
        unitOfWork.RunAsync(async t =>
        {
            var started = await simulator.StartRecipientAccountApplicationAsync(applicantName, returnUrl, t);
            await accounts.RecordRecipientAccountApplicationAsync(accountId, started.Reference, t);
            db.StartedApplications.Add(new StartedApplication { ProviderReference = started.Reference, Url = started.SimulatorUrl });
            await db.SaveChangesAsync(t);
            return started.SimulatorUrl;
        }, ct);

    public async Task<string?> GetRecipientAccountApplicationUrlAsync(string providerReference, CancellationToken ct = default) =>
        await db.StartedApplications.AsNoTracking()
            .Where(a => a.ProviderReference == providerReference)
            .Select(a => a.Url)
            .SingleOrDefaultAsync(ct);
}
