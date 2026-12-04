using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Presentkort.Listings;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Listings;

/// <summary>FR3's rules for publishing a listing that the database and the clock decide: the validity date and duplicate codes.</summary>
public sealed class PublishTests(PostgresContainer postgres)
{
    private const string Duplicate = "Koden finns redan till salu eller är såld hos den här handlaren.";

    [Fact]
    public async Task ValidUntilLastsToEndOfDaySwedishTime()
    {
        var clock = new FakeTimeProvider();
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync(),
            new Dictionary<string, string?> { ["Settings:ComplaintPeriod"] = "00:10:00" },
            s => s.AddSingleton<TimeProvider>(clock));
        var merchant = await app.AddMerchantAsync("Stadens Bokhandel");
        var seller = await app.CreateSellerAsync("19900101-1234", "Sara Säljare");

        // Winter time, UTC+1: 23:45 leaves 15 minutes of 2026-12-04, 23:55 leaves 5.
        clock.SetUtcNow(new DateTimeOffset(2026, 12, 4, 22, 45, 0, TimeSpan.Zero));
        var accepted = await app.PublishAsync(seller, merchant, validUntil: "2026-12-04", code: "WINTER-1");
        Assert.True(accepted.Published);
        Assert.Equal(ListingStatus.Active, await StatusAsync(app, seller, accepted.ListingId!.Value));

        clock.SetUtcNow(new DateTimeOffset(2026, 12, 4, 22, 55, 0, TimeSpan.Zero));
        var refused = await app.PublishAsync(seller, merchant, validUntil: "2026-12-04", code: "WINTER-2");
        Assert.False(refused.Published);
        Assert.Equal("Kortet måste gälla minst hela reklamationstiden.", refused.Errors[nameof(PublishRequest.ValidUntil)]);

        // Summer time, UTC+2: the same Swedish clock times are two hours before midnight UTC.
        clock.SetUtcNow(new DateTimeOffset(2027, 7, 1, 21, 50, 0, TimeSpan.Zero));
        Assert.True((await app.PublishAsync(seller, merchant, validUntil: "2027-07-01", code: "SUMMER-1")).Published);
        clock.SetUtcNow(new DateTimeOffset(2027, 7, 1, 21, 50, 1, TimeSpan.Zero));
        Assert.False((await app.PublishAsync(seller, merchant, validUntil: "2027-07-01", code: "SUMMER-2")).Published);

        Assert.Equal(2L, await app.CountListingsAsync());
    }

    [Fact]
    public async Task LastRepresentableValidUntilAccepted()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        var merchant = await app.AddMerchantAsync("Stadens Bokhandel");
        var seller = await app.CreateSellerAsync("19900101-1234", "Sara Säljare");

        Assert.True((await app.PublishAsync(seller, merchant, validUntil: "9999-12-31", code: "FAR-FUTURE")).Published);
    }

    [Fact]
    public async Task SameCodeAtSameMerchantRefused()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        var stadens = await app.AddMerchantAsync("Stadens Bokhandel");
        var ahlens = await app.AddMerchantAsync("Åhléns");
        var sara = await app.CreateSellerAsync("19900101-1234", "Sara Säljare");
        var karl = await app.CreateSellerAsync("19851212-5678", "Karl Köpare");

        foreach (var status in new[] { ListingStatus.Active, ListingStatus.Reserved, ListingStatus.Sold, ListingStatus.Removed })
        {
            var existing = await app.PublishValidAsync(sara, stadens, "abcd-1234 ");
            await app.SetStatusAsync(existing, status);

            var result = await app.PublishAsync(karl, stadens, code: "ABCD1234");
            if (status == ListingStatus.Removed)
            {
                Assert.True(result.Published, $"Refused while the existing listing is {status}");
                await app.SetStatusAsync(result.ListingId!.Value, ListingStatus.Removed);
            }
            else
            {
                Assert.False(result.Published, $"Accepted while the existing listing is {status}");
                Assert.Equal(Duplicate, result.Errors[nameof(PublishRequest.Code)]);
            }

            await app.SetStatusAsync(existing, ListingStatus.Removed);
        }

        // Another merchant's listing with the same code does not block it.
        await app.PublishValidAsync(sara, stadens, "abcd-1234 ");
        Assert.True((await app.PublishAsync(karl, ahlens, code: "ABCD1234")).Published);
    }

    [Fact]
    public async Task ConcurrentPublishOfSameCode()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        var merchant = await app.AddMerchantAsync("Stadens Bokhandel");
        var seller = await app.CreateSellerAsync("19900101-1234", "Sara Säljare");

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(i =>
            Task.Run(() => app.PublishAsync(seller, merchant, code: i % 2 == 0 ? "abcd-1234" : "ABCD 1234"))));

        Assert.Single(results, r => r.Published);
        Assert.All(results.Where(r => !r.Published), r => Assert.Equal(Duplicate, r.Errors[nameof(PublishRequest.Code)]));
        Assert.Equal(1L, await app.CountListingsAsync());

        // The database itself refuses a second listing with the code in a blocking status, also past the function's check,
        // and accepts one that is removed.
        var stored = await app.ScalarAsync<byte[]>("SELECT \"CodeHmac\" FROM listings_listing");
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => InsertAsync(app, merchant, seller, stored, ListingStatus.Sold));
        Assert.Equal(ListingsDbContext.BlockingCodeIndex, Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
        await InsertAsync(app, merchant, seller, stored, ListingStatus.Removed);
        Assert.Equal(2L, await app.CountListingsAsync());
    }

    [Fact]
    public async Task CodeStoredOnlyEncrypted()
    {
        const string code = "QW7R-2K9M-XP4T";
        var connectionString = await postgres.NewDatabaseAsync();
        Guid seller;
        Guid listing;
        await using (var app = new PresentkortApp(connectionString))
        {
            var merchant = await app.AddMerchantAsync("Stadens Bokhandel");
            seller = await app.CreateSellerAsync("19900101-1234", "Sara Säljare");
            listing = await app.PublishValidAsync(seller, merchant, code);

            // No column of the listing holds the code or its normalized form, in any case.
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var command = new NpgsqlCommand("SELECT row_to_json(l)::text FROM listings_listing l", connection);
            var row = (string)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
            foreach (var form in new[] { code, "QW7R2K9MXP4T" })
            {
                Assert.DoesNotContain(form, row, StringComparison.OrdinalIgnoreCase);
            }

            Assert.StartsWith($"{PresentkortApp.CodeKeyId}:", await app.ScalarAsync<string>("SELECT \"EncryptedCode\" FROM listings_listing"));
            Assert.DoesNotContain(app.Logs, line => line.Contains(code, StringComparison.OrdinalIgnoreCase)
                || line.Contains("QW7R2K9MXP4T", StringComparison.OrdinalIgnoreCase));
        }

        // A new active key: the stored code is still read with its earlier key id.
        await using (var app = new PresentkortApp(connectionString, new Dictionary<string, string?>
        {
            ["GiftCardCode:ActiveKeyId"] = "test2",
            ["GiftCardCode:EncryptionKeys:test2"] = PresentkortApp.NewKey(),
        }))
        {
            await using var scope = app.Services.CreateAsyncScope();
            var mine = await scope.ServiceProvider.GetRequiredService<IListings>().GetMyListingAsync(seller, listing, TestContext.Current.CancellationToken);
            Assert.Equal(code, mine!.Code);
        }
    }

    private static async Task<ListingStatus> StatusAsync(PresentkortApp app, Guid seller, Guid listing)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var mine = await scope.ServiceProvider.GetRequiredService<IListings>().GetMyListingAsync(seller, listing, TestContext.Current.CancellationToken);
        return mine!.Status;
    }

    private static async Task InsertAsync(PresentkortApp app, Guid merchant, Guid seller, byte[] hmac, ListingStatus status)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ListingsDbContext>();
        db.Listings.Add(new Listing
        {
            Id = Guid.CreateVersion7(),
            SellerId = seller,
            MerchantId = merchant,
            Balance = 500,
            Price = 420,
            ValidUntil = new DateOnly(2030, 12, 31),
            EncryptedCode = "not-read",
            CodeHmac = hmac,
            Status = status,
            CreatedAt = DateTimeOffset.UtcNow,
            ChangedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
