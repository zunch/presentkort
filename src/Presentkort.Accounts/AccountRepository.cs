using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Presentkort.Accounts.Login;
using Presentkort.Shared.Persistence;

namespace Presentkort.Accounts;

internal sealed class AccountRepository(AccountsDbContext db, UnitOfWork unitOfWork, TimeProvider time)
{
    public Task<Account?> FindAsync(Guid id, CancellationToken ct) =>
        db.Accounts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, ct);

    /// <summary>The session's account, or null for a logged-out visitor or an account that no longer exists.</summary>
    public async Task<Account?> FindAsync(ClaimsPrincipal user, CancellationToken ct) =>
        Session.AccountId(user) is { } id ? await FindAsync(id, ct) : null;

    /// <summary>The account with the personal identity number from BankID; created with the name from BankID the first time.</summary>
    public async Task<Account> FindOrCreateAsync(string personalIdentityNumber, string name, CancellationToken ct)
    {
        try
        {
            return await unitOfWork.RunAsync(t => FindOrAddAsync(personalIdentityNumber, name, t), ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A concurrent first login with the same personal identity number created the account first.
            return await db.Accounts.AsNoTracking().SingleAsync(a => a.PersonalIdentityNumber == personalIdentityNumber, ct);
        }
    }

    public Task SaveEmailAsync(Guid id, string email, CancellationToken ct) =>
        unitOfWork.RunAsync(t => db.Accounts.Where(a => a.Id == id)
            .ExecuteUpdateAsync(a => a.SetProperty(x => x.Email, email), t), ct);

    private async Task<Account> FindOrAddAsync(string personalIdentityNumber, string name, CancellationToken ct)
    {
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(a => a.PersonalIdentityNumber == personalIdentityNumber, ct);
        if (account is not null)
        {
            return account;
        }

        account = new Account
        {
            Id = Guid.CreateVersion7(),
            PersonalIdentityNumber = personalIdentityNumber,
            Name = name,
            CreatedAt = time.GetUtcNow(),
        };
        db.Accounts.Add(account);
        await db.SaveChangesAsync(ct);
        return account;
    }
}
