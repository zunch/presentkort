using System.Text.RegularExpressions;
using Presentkort.Listings;
using Presentkort.Tests.TestHost;
using static Microsoft.Playwright.Assertions;

namespace Presentkort.E2E;

/// <summary>Sälj opens the seller's listings in tabs per status, or the empty state.</summary>
public sealed class MyListingsTests(PostgresContainer postgres, BrowserFixture browser)
{
    [Fact]
    public async Task MyListingsByStatus()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var stadens = await e2e.App.AddMerchantAsync("Stadens Bokhandel");
        var filmstaden = await e2e.App.AddMerchantAsync("Filmstaden");
        var seller = await e2e.App.CreateSellerAsync("19900101-1234", "Sara Säljare");
        await e2e.App.PublishValidAsync(seller, stadens, "ACTIVE-1", price: "420");
        var newest = await e2e.App.PublishValidAsync(seller, filmstaden, "ACTIVE-2", price: "250");
        await e2e.App.SetStatusAsync(await e2e.App.PublishValidAsync(seller, stadens, "SOLD-1", price: "850", balance: "1000"), ListingStatus.Sold);
        await e2e.App.SetStatusAsync(await e2e.App.PublishValidAsync(seller, filmstaden, "REMOVED-1", price: "160"), ListingStatus.Removed);

        // A logged-out visitor is sent to log in.
        var visitor = await e2e.NewPageAsync();
        await visitor.GotoAsync("/");
        await SellTab(visitor).ClickAsync();
        await Expect(visitor).ToHaveURLAsync(new Regex("/login[?]returnUrl=%2Fmy-listings$"));

        var sara = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(sara, "19900101-1234", "Sara Säljare", "sara@exempel.se");
        await SellTab(sara).ClickAsync();
        await Expect(sara).ToHaveURLAsync($"{e2e.Url}/my-listings");
        var tabs = sara.GetByRole(AriaRole.Navigation, new() { Name = "Status" }).GetByRole(AriaRole.Link);
        await Expect(tabs).ToHaveTextAsync(["Aktiva (2)", "Reserverade (0)", "Sålda (1)", "Borttagna (1)"]);
        await Expect(tabs.Nth(0)).ToHaveAttributeAsync("aria-current", "page");
        var rows = sara.GetByTestId("my-listing");
        await Expect(rows.Locator(".price")).ToHaveTextAsync(["250 kr", "420 kr"]);
        await Expect(rows.Nth(0)).ToContainTextAsync("Saldo 500 kr · Filmstaden");
        await Expect(rows.Nth(0)).ToContainTextAsync("Giltig till 2030-12-31");
        await Expect(rows.Locator(".badge")).ToHaveTextAsync(["Aktiv", "Aktiv"]);
        await Expect(sara.GetByRole(AriaRole.Link, new() { Name = "+ Lägg upp annons" })).ToHaveAttributeAsync("href", "/listings/new");

        foreach (var (tab, price, badge, moment) in new[]
        {
            ("Sålda (1)", "850 kr", "Såld", "Såld "), ("Borttagna (1)", "160 kr", "Borttagen", "Borttagen "),
        })
        {
            await tabs.GetByText(tab).ClickAsync();
            await Expect(tabs.GetByText(tab)).ToHaveAttributeAsync("aria-current", "page");
            await Expect(rows.Locator(".price")).ToHaveTextAsync([price]);
            await Expect(rows.Locator(".badge")).ToHaveTextAsync([badge]);
            await Expect(rows).ToContainTextAsync(new Regex($"{moment}\\d{{4}}-\\d{{2}}-\\d{{2}} \\d{{2}}:\\d{{2}}"));
        }

        await tabs.GetByText("Reserverade (0)").ClickAsync();
        await Expect(rows).ToHaveCountAsync(0);
        await Expect(sara.GetByText("Inga annonser här.")).ToBeVisibleAsync();

        // An active row opens Min annons.
        await tabs.GetByText("Aktiva (2)").ClickAsync();
        await rows.Nth(0).ClickAsync();
        await Expect(sara).ToHaveURLAsync($"{e2e.Url}/my-listings/{newest}");
        await Expect(sara.GetByTestId("status")).ToHaveTextAsync("Aktiv");
        await Expect(sara.GetByTestId("code")).ToHaveTextAsync("ACTIVE-2");

        // Karl has no listings.
        var karl = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(karl, "19851212-5678", "Karl Köpare", "karl@exempel.se");
        await SellTab(karl).ClickAsync();
        await Expect(karl.GetByText("Du har inga annonser")).ToBeVisibleAsync();
        await Expect(karl.GetByRole(AriaRole.Link, new() { Name = "Lägg upp annons", Exact = true })).ToHaveAttributeAsync("href", "/listings/new");
        await Expect(karl.GetByTestId("my-listing")).ToHaveCountAsync(0);
    }

    private static ILocator SellTab(IPage page) =>
        page.Locator("nav.bottomnav").GetByRole(AriaRole.Link, new() { Name = "Sälj" });
}
