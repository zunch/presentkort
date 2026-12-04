using Microsoft.Extensions.DependencyInjection;
using Presentkort.Listings;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Listings;

/// <summary>The platform owner's merchant list: added merchants in Swedish order with their active listings, and no two with the same name.</summary>
public sealed class MerchantListTests(PostgresContainer postgres)
{
    [Fact]
    public async Task AddAndListMerchants()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        var ct = TestContext.Current.CancellationToken;
        await using var scope = app.Services.CreateAsyncScope();
        var listings = scope.ServiceProvider.GetRequiredService<IListings>();

        var ahlens = await app.AddMerchantAsync("Åhléns");
        var filmstaden = await app.AddMerchantAsync("Filmstaden");
        var seller = await app.CreateSellerAsync("19900101-1234", "Sara Säljare");
        await app.PublishValidAsync(seller, filmstaden, "FILM-1");
        await app.PublishValidAsync(seller, filmstaden, "FILM-2");
        await app.SetStatusAsync(await app.PublishValidAsync(seller, filmstaden, "FILM-3"), ListingStatus.Sold);
        await app.PublishValidAsync(seller, ahlens, "AHL-1");

        var added = await listings.AddMerchantAsync("Clas Ohlson", ct);
        Assert.True(added.Added);
        Assert.Equal(
            [new MerchantSummary(added.MerchantId!.Value, "Clas Ohlson", 0), new MerchantSummary(filmstaden, "Filmstaden", 2), new MerchantSummary(ahlens, "Åhléns", 1)],
            await listings.GetMerchantListAsync(ct));

        Assert.Equal(new AddMerchantResult(null, "Det finns redan en handlare med det namnet."), await listings.AddMerchantAsync(" åhléns ", ct));
        Assert.Equal(new AddMerchantResult(null, "Obligatoriskt"), await listings.AddMerchantAsync("", ct));
        Assert.Equal(new AddMerchantResult(null, "Obligatoriskt"), await listings.AddMerchantAsync("   ", ct));
        Assert.Equal(new AddMerchantResult(null, "Obligatoriskt"), await listings.AddMerchantAsync(null, ct));

        Assert.Equal(3L, await app.ScalarAsync<long>("SELECT count(*) FROM listings_merchant"));
        Assert.Equal(1L, await app.ScalarAsync<long>("SELECT count(*) FROM listings_merchant WHERE lower(\"Name\") = 'åhléns'"));
    }
}
