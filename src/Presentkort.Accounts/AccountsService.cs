using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Presentkort.Accounts.Login;
using Presentkort.Shared.Persistence;

namespace Presentkort.Accounts;

internal sealed class AccountsService(AccountRepository repository, AccountsDbContext db, UnitOfWork unitOfWork, TimeProvider time) : IAccounts
{
    public async Task<CurrentAccount?> GetCurrentAccountAsync(ClaimsPrincipal user, CancellationToken ct = default)
    {
        if (await repository.FindAsync(user, ct) is not { } account)
        {
            return null;
        }

        return new CurrentAccount(account.Id, account.Name, account.Email, Session.HasPlatformOwnerRole(user));
    }

    public async Task<AccountDetails?> GetAccountDetailsAsync(Guid accountId, CancellationToken ct = default) =>
        await repository.FindAsync(accountId, ct) is { } account
            ? new AccountDetails(account.Id, account.Name, account.Email)
            : null;

    public async Task<RecipientAccount> GetRecipientAccountAsync(Guid accountId, CancellationToken ct = default)
    {
        var newest = await db.RecipientAccountApplications.AsNoTracking()
            .Where(a => a.AccountId == accountId)
            .OrderByDescending(a => a.Id)
            .FirstOrDefaultAsync(ct);
        var status = newest?.Status switch
        {
            RecipientAccountApplicationStatus.Applied => RecipientAccountStatus.Applied,
            RecipientAccountApplicationStatus.Opened => RecipientAccountStatus.Opened,
            RecipientAccountApplicationStatus.Denied => RecipientAccountStatus.Denied,
            _ => RecipientAccountStatus.None,
        };
        return new RecipientAccount(status, newest?.ProviderReference);
    }

    public async Task<bool> MayPublishAsync(Guid accountId, CancellationToken ct = default) =>
        (await GetRecipientAccountAsync(accountId, ct)).Status == RecipientAccountStatus.Opened;

    public Task RecordRecipientAccountApplicationAsync(Guid accountId, string providerReference, CancellationToken ct = default) =>
        unitOfWork.RunAsync(async t =>
        {
            db.RecipientAccountApplications.Add(new RecipientAccountApplication
            {
                AccountId = accountId,
                ProviderReference = providerReference,
                AppliedAt = time.GetUtcNow(),
            });
            await db.SaveChangesAsync(t);
        }, ct);

    public Task<bool> ApplyRecipientAccountOutcomeAsync(string providerReference, RecipientAccountOutcome outcome, CancellationToken ct = default)
    {
        var status = outcome switch
        {
            RecipientAccountOutcome.Opened => RecipientAccountApplicationStatus.Opened,
            RecipientAccountOutcome.Denied => RecipientAccountApplicationStatus.Denied,
            RecipientAccountOutcome.Cancelled => RecipientAccountApplicationStatus.Cancelled,
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, null),
        };
        var now = time.GetUtcNow();

        // One conditional UPDATE: an outcome for an older application, or a second outcome, changes nothing.
        return unitOfWork.RunAsync(async t => await db.RecipientAccountApplications
            .Where(a => a.ProviderReference == providerReference
                && a.Status == RecipientAccountApplicationStatus.Applied
                && !db.RecipientAccountApplications.Any(newer => newer.AccountId == a.AccountId && newer.Id > a.Id))
            .ExecuteUpdateAsync(a => a
                .SetProperty(x => x.Status, status)
                .SetProperty(x => x.DecidedAt, now), t) == 1, ct);
    }
}
