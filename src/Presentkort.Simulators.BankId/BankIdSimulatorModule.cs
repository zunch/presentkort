using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Shared.Persistence;

namespace Presentkort.Simulators.BankId;

public static class BankIdSimulatorModule
{
    public const string TablePrefix = "bankid_simulator_";

    public static IServiceCollection AddBankIdSimulator(this IServiceCollection services)
    {
        services.AddModuleDbContext<BankIdSimulatorDbContext>(TablePrefix);
        services.AddScoped<BankIdSimulator>();
        services.AddScoped<IBankIdSimulator>(sp => sp.GetRequiredService<BankIdSimulator>());
        services.AddScoped<PreviouslyUsedTestIdentities>();
        return services;
    }
}

internal sealed class BankIdSimulatorDbContextFactory : IDesignTimeDbContextFactory<BankIdSimulatorDbContext>
{
    public BankIdSimulatorDbContext CreateDbContext(string[] args) =>
        PersistenceRegistration.CreateForDesignTime<BankIdSimulatorDbContext>(BankIdSimulatorModule.TablePrefix, (options, unitOfWork) => new(options, unitOfWork));
}
