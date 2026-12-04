using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Accounts;
using Presentkort.Listings;

namespace Presentkort.Tests.TestHost;

/// <summary>Merchants, sellers and listings set up through the modules' functions and Listings' own persistence.</summary>
internal static class ListingSteps
{
    public static async Task<Guid> AddMerchantAsync(this PresentkortApp app, string name)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IListings>().AddMerchantAsync(name, TestContext.Current.CancellationToken);
        Assert.True(result.Added, result.Error);
        return result.MerchantId!.Value;
    }

    /// <summary>An account whose recipient account the payment provider has opened, so that it may publish.</summary>
    public static async Task<Guid> CreateSellerAsync(this PresentkortApp app, string personalIdentityNumber, string name)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var ct = TestContext.Current.CancellationToken;
        var account = await scope.ServiceProvider.GetRequiredService<AccountRepository>().FindOrCreateAsync(personalIdentityNumber, name, ct);
        var accounts = scope.ServiceProvider.GetRequiredService<IAccounts>();
        var reference = "test-" + Guid.NewGuid();
        await accounts.RecordRecipientAccountApplicationAsync(account.Id, reference, ct);
        Assert.True(await accounts.ApplyRecipientAccountOutcomeAsync(reference, RecipientAccountOutcome.Opened, ct));
        return account.Id;
    }

    public static async Task<PublishResult> PublishAsync(
        this PresentkortApp app, Guid sellerId, Guid? merchantId, string balance = "500", string price = "420",
        string validUntil = "2030-12-31", string code = "QW7R-2K9M-XP4T")
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IListings>()
            .PublishAsync(new PublishRequest(sellerId, merchantId, balance, price, validUntil, code), TestContext.Current.CancellationToken);
    }

    public static async Task<Guid> PublishValidAsync(
        this PresentkortApp app, Guid sellerId, Guid merchantId, string code, string price = "420", string balance = "500")
    {
        var result = await app.PublishAsync(sellerId, merchantId, code: code, price: price, balance: balance);
        Assert.True(result.Published, string.Join(", ", result.Errors.Select(e => $"{e.Key}: {e.Value}")));
        return result.ListingId!.Value;
    }

    /// <summary>Sets a listing's status through Listings' persistence, as later stories' reservation, sale and removal will.</summary>
    public static async Task SetStatusAsync(this PresentkortApp app, Guid listingId, ListingStatus status)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ListingsDbContext>();
        Assert.Equal(1, await db.Listings.Where(l => l.Id == listingId)
            .ExecuteUpdateAsync(l => l.SetProperty(x => x.Status, status), TestContext.Current.CancellationToken));
    }

    public static Task<long> CountListingsAsync(this PresentkortApp app) =>
        app.ScalarAsync<long>("SELECT count(*) FROM listings_listing");
}
