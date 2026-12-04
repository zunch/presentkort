using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Persistence;

/// <summary>The bank account stays at the payment provider: only the simulator's tables hold it, and no log line does.</summary>
public sealed class BankAccountTests(PostgresContainer postgres)
{
    private const string BankAccount = "9471-3, 864 202 975-1";
    private const string AccountNumber = "864 202 975-1";

    [Fact]
    public async Task BankAccountOnlyInSimulatorTables()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        using var browser = new WebClient(app);
        await browser.LogInAsync("19900101-1234", "Sara Säljare");

        await browser.OpenAsync("/recipient-account");
        await browser.SubmitAsync("apply");
        Assert.Equal("/simulator/payment-provider/recipient-account", browser.Url!.AbsolutePath);
        await browser.SubmitAsync("recipient-account-application", ("BankAccount", BankAccount), ("Outcome", "Opened"));
        Assert.Equal("/recipient-account", browser.Url!.AbsolutePath);
        await app.RunPollerPassAsync();
        await browser.OpenAsync("/recipient-account");
        Assert.Contains("Mottagarkontot är öppnat", browser.Text);

        var columns = await TextColumnsAsync(app);
        var found = new List<string>();
        foreach (var (table, column) in columns)
        {
            var hits = await app.ScalarAsync<long>($"SELECT count(*) FROM \"{table}\" WHERE \"{column}\" LIKE '%' || @p || '%'", AccountNumber);
            if (hits > 0)
            {
                found.Add($"{table}.{column}");
            }
        }

        // The simulator holds it, so the search would find it anywhere else.
        Assert.Equal(["payment_provider_simulator_recipient_account_application.BankAccount"], found);
        Assert.DoesNotContain(app.Logs, line => line.Contains(AccountNumber) || line.Contains(BankAccount));
    }

    private static async Task<List<(string Table, string Column)>> TextColumnsAsync(PresentkortApp app)
    {
        await using var connection = new Npgsql.NpgsqlConnection(app.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new Npgsql.NpgsqlCommand(
            """
            SELECT table_name, column_name FROM information_schema.columns
            WHERE table_schema = 'public' AND data_type IN ('text', 'character varying')
            """, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var columns = new List<(string, string)>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            columns.Add((reader.GetString(0), reader.GetString(1)));
        }

        Assert.Contains(columns, c => c.Item1.StartsWith("accounts_", StringComparison.Ordinal));
        Assert.Contains(columns, c => c.Item1.StartsWith("payment_provider_", StringComparison.Ordinal) && !c.Item1.StartsWith("payment_provider_simulator_", StringComparison.Ordinal));
        return columns;
    }
}
