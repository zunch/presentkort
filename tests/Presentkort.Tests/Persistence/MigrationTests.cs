using Npgsql;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Persistence;

/// <summary>The schema comes only from the migrations, which run against an empty database at startup.</summary>
public sealed class MigrationTests(PostgresContainer postgres)
{
    [Fact]
    public async Task EmptyDatabaseGetsSchemaAtStartup()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        Assert.Equal(0, await app.ScalarAsync<long>("SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public'"));

        using var _ = app.CreateClient();

        string[] tables =
        [
            "accounts_account", "accounts_recipient_account_application", "accounts_ef_migrations",
            "bankid_simulator_order", "bankid_simulator_ef_migrations",
            "payment_provider_processed_message", "payment_provider_started_application", "payment_provider_ef_migrations",
            "payment_provider_simulator_recipient_account_application", "payment_provider_simulator_message",
            "payment_provider_simulator_ef_migrations",
        ];
        foreach (var table in tables)
        {
            Assert.Equal(1, await app.ScalarAsync<long>(
                "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_name = @p", table));
        }

        // The poller looks for queued messages through an index on their status.
        Assert.Equal(1, await app.ScalarAsync<long>(
            """
            SELECT count(*) FROM pg_indexes
            WHERE tablename = 'payment_provider_simulator_message' AND indexdef LIKE '%("Status")'
            """));

        // A message id is processed once.
        const string processed = """
            INSERT INTO payment_provider_processed_message ("MessageId", "ProcessedAt")
            VALUES ('6f1c0a52-3a51-4c3e-9a07-1f4ea1b1e001', now())
            """;
        await app.ScalarAsync<object?>(processed);
        var duplicate = await Assert.ThrowsAsync<PostgresException>(() => app.ScalarAsync<object?>(processed));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, duplicate.SqlState);

        const string insert = """
            INSERT INTO accounts_account ("Id", "PersonalIdentityNumber", "Name", "CreatedAt")
            VALUES (gen_random_uuid(), '19800101-0001', 'First', now())
            """;
        await app.ScalarAsync<object?>(insert);
        var error = await Assert.ThrowsAsync<PostgresException>(() => app.ScalarAsync<object?>(insert));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
    }
}
