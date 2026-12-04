using Microsoft.EntityFrameworkCore;
using Presentkort.Shared.Persistence;

namespace Presentkort.Simulators.BankId;

internal sealed class BankIdSimulatorDbContext(DbContextOptions<BankIdSimulatorDbContext> options, UnitOfWork unitOfWork)
    : ModuleDbContext(options, unitOfWork)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(order =>
        {
            order.ToTable(BankIdSimulatorModule.TablePrefix + "order");
            order.HasKey(o => o.Reference);
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            order.Property(o => o.PersonalIdentityNumber).HasMaxLength(13);
            order.Property(o => o.Name).HasMaxLength(200);
            order.Property(o => o.ReturnUrl).HasMaxLength(2000);
        });
    }
}
