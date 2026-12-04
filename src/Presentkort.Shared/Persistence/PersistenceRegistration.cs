using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Presentkort.Shared.Persistence;

public static class PersistenceRegistration
{
    private const string ConnectionStringName = "Presentkort";

    /// <summary>
    /// Registers the data source for the connection string <c>ConnectionStrings:Presentkort</c>, the unit of work,
    /// and the migrations run at startup. The app refuses to start without a connection string.
    /// </summary>
    public static IServiceCollection AddPresentkortPersistence(this IServiceCollection services)
    {
        services.AddOptions<DatabaseOptions>()
            .Configure<IConfiguration>((o, configuration) => o.ConnectionString = configuration.GetConnectionString(ConnectionStringName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString),
                $"ConnectionStrings:{ConnectionStringName} is missing from the environment's settings.")
            .ValidateOnStart();
        services.AddSingleton(sp => NpgsqlDataSource.Create(sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString!));
        services.AddScoped<UnitOfWork>();
        services.AddHostedService<ModuleMigrator>();
        return services;
    }

    /// <summary>
    /// Registers a module's DbContext on the shared connection, with its own migrations history table so that
    /// several contexts can share the database, and has it migrated at startup.
    /// </summary>
    public static IServiceCollection AddModuleDbContext<TContext>(this IServiceCollection services, string tablePrefix)
        where TContext : ModuleDbContext
    {
        services.AddDbContext<TContext>((sp, options) =>
            ConfigureNpgsql(options, sp.GetRequiredService<UnitOfWork>().Connection, tablePrefix));
        services.AddSingleton(new ModuleDatabase(typeof(TContext)));
        return services;
    }

    /// <summary>
    /// Creates a module's DbContext with the same options as at runtime, for the module's design-time factory
    /// (dotnet ef). The migration tools that only read the model never open the connection.
    /// </summary>
    public static TContext CreateForDesignTime<TContext>(
        string tablePrefix, Func<DbContextOptions<TContext>, UnitOfWork, TContext> create)
        where TContext : ModuleDbContext
    {
        var unitOfWork = new UnitOfWork(NpgsqlDataSource.Create("Host=localhost;Database=presentkort"));
        var builder = new DbContextOptionsBuilder<TContext>();
        ConfigureNpgsql(builder, unitOfWork.Connection, tablePrefix);
        return create(builder.Options, unitOfWork);
    }

    private static string HistoryTable(string tablePrefix) => tablePrefix + "ef_migrations";

    private static void ConfigureNpgsql(DbContextOptionsBuilder options, NpgsqlConnection connection, string tablePrefix) =>
        options.UseNpgsql(connection, npgsql => npgsql.MigrationsHistoryTable(HistoryTable(tablePrefix)));
}

internal sealed record ModuleDatabase(Type ContextType);

internal sealed class DatabaseOptions
{
    public string? ConnectionString { get; set; }
}
