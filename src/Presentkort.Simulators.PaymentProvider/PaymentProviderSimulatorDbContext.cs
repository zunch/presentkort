using Microsoft.EntityFrameworkCore;
using Presentkort.Shared.Persistence;

namespace Presentkort.Simulators.PaymentProvider;

internal sealed class PaymentProviderSimulatorDbContext(DbContextOptions<PaymentProviderSimulatorDbContext> options, UnitOfWork unitOfWork)
    : ModuleDbContext(options, unitOfWork)
{
    public const string MessageTable = PaymentProviderSimulatorModule.TablePrefix + "message";

    public DbSet<RecipientAccountApplication> RecipientAccountApplications => Set<RecipientAccountApplication>();
    public DbSet<ProviderMessage> Messages => Set<ProviderMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RecipientAccountApplication>(application =>
        {
            application.ToTable(PaymentProviderSimulatorModule.TablePrefix + "recipient_account_application");
            application.HasKey(a => a.Reference);
            application.Property(a => a.ApplicantName).HasMaxLength(200);
            application.Property(a => a.ReturnUrl).HasMaxLength(2000);
            application.Property(a => a.BankAccount).HasMaxLength(40);
            application.Property(a => a.Outcome).HasConversion<string>().HasMaxLength(20);
        });

        modelBuilder.Entity<ProviderMessage>(message =>
        {
            message.ToTable(MessageTable);
            message.HasKey(m => m.Id);
            message.Property(m => m.Type).HasConversion<string>().HasMaxLength(50);
            message.Property(m => m.Reference).HasMaxLength(100);
            message.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);
            // The poller looks for queued messages.
            message.HasIndex(m => m.Status);
        });
    }
}
