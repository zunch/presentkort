using Npgsql;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Persistence;

/// <summary>SC03: the schema comes only from the migrations, which run against an empty database at startup.</summary>
public sealed class MigrationTests(PostgresContainer postgres)
{
    [Fact]
    public async Task EmptyDatabaseGetsSchemaAtStartup()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        Assert.Equal(0, await app.ScalarAsync<long>("SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public'"));

        using var _ = app.CreateClient();

        string[] tables = ["accounts_account", "accounts_ef_migrations", "bankid_simulator_order", "bankid_simulator_ef_migrations"];
        foreach (var table in tables)
        {
            Assert.Equal(1, await app.ScalarAsync<long>(
                "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_name = @p", table));
        }

        const string insert = """
            INSERT INTO accounts_account ("Id", "PersonalIdentityNumber", "Name", "CreatedAt")
            VALUES (gen_random_uuid(), '19800101-0001', 'First', now())
            """;
        await app.ScalarAsync<object?>(insert);
        var error = await Assert.ThrowsAsync<PostgresException>(() => app.ScalarAsync<object?>(insert));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }
}
