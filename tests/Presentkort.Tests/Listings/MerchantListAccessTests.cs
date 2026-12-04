using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Listings;

/// <summary>The platform owner's pages, and adding a merchant, require the platform owner role.</summary>
public sealed class MerchantListAccessTests(PostgresContainer postgres)
{
    private static readonly string[] Pages = ["/platform-owner", "/merchants"];

    [Fact]
    public async Task PlatformOwnerPagesRequireRole()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());

        // A logged-in account without the role is refused, and so is its direct post.
        using var account = new WebClient(app);
        await account.LogInAsync("19900101-1234", "Sara Säljare");
        foreach (var page in Pages)
        {
            await account.OpenAsync(page);
            Assert.Equal("/access-denied", account.Url!.AbsolutePath);
        }

        await account.OpenAsync("/more");
        await account.PostAsync("/merchants", "add-merchant", ("Name", "Clas Ohlson"));
        Assert.Equal("/access-denied", account.Url!.AbsolutePath);

        // A logged-out visitor is sent to log in, and so is its direct post.
        using var visitor = new WebClient(app);
        foreach (var page in Pages)
        {
            await visitor.OpenAsync(page);
            Assert.Equal("/login", visitor.Url!.AbsolutePath);
            Assert.Equal($"?returnUrl={Uri.EscapeDataString(page)}", visitor.Url.Query);
        }

        await visitor.OpenAsync("/login");
        await visitor.PostAsync("/merchants", "add-merchant", ("Name", "Clas Ohlson"));
        Assert.Equal("/login", visitor.Url!.AbsolutePath);

        Assert.Equal(0L, await app.ScalarAsync<long>("SELECT count(*) FROM listings_merchant"));

        // With the role, the same post adds the merchant.
        using var owner = new WebClient(app);
        await owner.LogInAsync("19700101-0000", "Petra Plattform");
        await owner.OpenAsync("/platform-owner/password");
        await owner.SubmitAsync("platform-owner", ("Password", PresentkortApp.PlatformOwnerPassword));
        Assert.Equal("/platform-owner", owner.Url!.AbsolutePath);
        await owner.OpenAsync("/more");
        await owner.PostAsync("/merchants", "add-merchant", ("Name", "Clas Ohlson"));
        Assert.Equal("/merchants", owner.Url!.AbsolutePath);
        Assert.Contains("Clas Ohlson", owner.Text);
        Assert.Equal(1L, await app.ScalarAsync<long>("SELECT count(*) FROM listings_merchant"));
    }
}
