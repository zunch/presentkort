using System.Security.Claims;
using Presentkort.Accounts.Login;

namespace Presentkort.Accounts;

internal sealed class AccountsService(AccountRepository repository) : IAccounts
{
    public async Task<CurrentAccount?> GetCurrentAccountAsync(ClaimsPrincipal user, CancellationToken ct = default)
    {
        if (Session.AccountId(user) is not { } id || await repository.FindAsync(id, ct) is not { } account)
        {
            return null;
        }

        return new CurrentAccount(account.Id, account.Name, account.Email, Session.HasPlatformOwnerRole(user));
    }

    public async Task<AccountDetails?> GetAccountDetailsAsync(Guid accountId, CancellationToken ct = default) =>
        await repository.FindAsync(accountId, ct) is { } account
            ? new AccountDetails(account.Id, account.Name, account.Email)
            : null;
}
