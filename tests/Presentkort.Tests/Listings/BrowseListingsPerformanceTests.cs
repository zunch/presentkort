using System.Diagnostics;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Listings;

/// <summary>NFR Performance: the listing list answers with p95 under 1 s with 500 active listings.</summary>
public sealed class BrowseListingsPerformanceTests(PostgresContainer postgres)
{
    private const int Requests = 50;

    [Fact]
    public async Task Answers500ListingsUnderOneSecond()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        var seller = await app.CreateSellerAsync("19900101-1234", "Sara Säljare");
        var merchants = new List<Guid>();
        foreach (var name in new[] { "Bio & Bistro", "Clas Ohlson", "Filmstaden", "Hemmafix Järn", "Stadens Bokhandel", "Åhléns" })
        {
            merchants.Add(await app.AddMerchantAsync(name));
        }

        for (var i = 0; i < 500; i++)
        {
            await app.PublishValidAsync(seller, merchants[i % merchants.Count], $"CODE-{i:D4}", price: (100 + i % 300).ToString());
        }

        using var client = app.CreateClient();
        foreach (var url in new[] { "/", $"/?merchant={merchants[2]}" })
        {
            // Warm up the page and the query plans before measuring.
            for (var i = 0; i < 5; i++)
            {
                (await client.GetAsync(url, TestContext.Current.CancellationToken)).EnsureSuccessStatusCode();
            }

            var times = new List<TimeSpan>();
            string html = "";
            for (var i = 0; i < Requests; i++)
            {
                var watch = Stopwatch.StartNew();
                var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
                html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
                watch.Stop();
                response.EnsureSuccessStatusCode();
                times.Add(watch.Elapsed);
            }

            Assert.Contains(url == "/" ? "500 annonser" : "83 annonser", html);
            var p95 = times.Order().ElementAt((int)Math.Ceiling(Requests * 0.95) - 1);
            Assert.True(p95 < TimeSpan.FromSeconds(1), $"p95 for {url} is {p95.TotalMilliseconds} ms");
        }
    }
}
