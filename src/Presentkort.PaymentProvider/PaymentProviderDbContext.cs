using Microsoft.EntityFrameworkCore;
using Presentkort.Shared.Persistence;

namespace Presentkort.PaymentProvider;

internal sealed class PaymentProviderDbContext(DbContextOptions<PaymentProviderDbContext> options, UnitOfWork unitOfWork)
    : ModuleDbContext(options, unitOfWork)
{
    public const string ProcessedMessageTable = PaymentProviderModule.TablePrefix + "processed_message";

    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();
    public DbSet<StartedApplication> StartedApplications => Set<StartedApplication>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProcessedMessage>(message =>
        {
            message.ToTable(ProcessedMessageTable);
            // The message id is the key, so each message is processed once.
            message.HasKey(m => m.MessageId);
        });

        modelBuilder.Entity<StartedApplication>(application =>
        {
            application.ToTable(PaymentProviderModule.TablePrefix + "started_application");
            application.HasKey(a => a.ProviderReference);
            application.Property(a => a.ProviderReference).HasMaxLength(100);
            application.Property(a => a.Url).HasMaxLength(2000);
        });
    }
}

/// <summary>A message from the payment provider that has been processed; a repeat of it is acknowledged and ignored.</summary>
internal sealed class ProcessedMessage
{
    public Guid MessageId { get; init; }
    public DateTimeOffset ProcessedAt { get; init; }
}

/// <summary>The provider's page for an application, so that an applicant who left it can continue.</summary>
internal sealed class StartedApplication
{
    public required string ProviderReference { get; init; }
    public required string Url { get; init; }
}
