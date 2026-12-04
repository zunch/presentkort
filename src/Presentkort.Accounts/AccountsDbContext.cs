using Microsoft.EntityFrameworkCore;
using Presentkort.Shared.Persistence;

namespace Presentkort.Accounts;

internal sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options, UnitOfWork unitOfWork)
    : ModuleDbContext(options, unitOfWork)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<RecipientAccountApplication> RecipientAccountApplications => Set<RecipientAccountApplication>();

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

        modelBuilder.Entity<RecipientAccountApplication>(application =>
        {
            application.ToTable(AccountsModule.TablePrefix + "recipient_account_application");
            application.HasKey(a => a.Id);
            application.Property(a => a.Id).UseIdentityAlwaysColumn();
            application.HasOne<Account>().WithMany().HasForeignKey(a => a.AccountId);
            application.HasIndex(a => a.AccountId);
            application.Property(a => a.ProviderReference).HasMaxLength(100);
            application.HasIndex(a => a.ProviderReference).IsUnique();
            application.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        });
    }
}
