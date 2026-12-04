using Microsoft.EntityFrameworkCore;
using Presentkort.Shared.Persistence;

namespace Presentkort.Accounts;

internal sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options, UnitOfWork unitOfWork)
    : ModuleDbContext(options, unitOfWork)
{
    public DbSet<Account> Accounts => Set<Account>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(account =>
        {
            account.ToTable(AccountsModule.TablePrefix + "account");
            account.HasKey(a => a.Id);
            account.Property(a => a.PersonalIdentityNumber).HasMaxLength(13);
            account.HasIndex(a => a.PersonalIdentityNumber).IsUnique();
            account.Property(a => a.Name).HasMaxLength(200);
            account.Property(a => a.Email).HasMaxLength(254);
        });
    }
}
