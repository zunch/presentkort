using System.Text.RegularExpressions;
using Presentkort.Listings;
using Presentkort.Tests.TestHost;
using static Microsoft.Playwright.Assertions;

namespace Presentkort.E2E;

/// <summary>Anyone browses the active listings newest first, filters on a merchant, and sees when there are none.</summary>
public sealed class BrowseListingsTests(PostgresContainer postgres, BrowserFixture browser)
{
    [Fact]
    public async Task NewestFirstFilterAndEmptyState()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        await e2e.App.AddMerchantAsync("Bio & Bistro");
        var filmstaden = await e2e.App.AddMerchantAsync("Filmstaden");
        var ahlens = await e2e.App.AddMerchantAsync("Åhléns");
        var seller = await e2e.App.CreateSellerAsync("19900101-1234", "Sara Säljare");
        var visitor = await e2e.NewPageAsync();

        // No active listings at all.
        await visitor.GotoAsync("/");
        await Expect(visitor.GetByText("Det finns inga annonser just nu.")).ToBeVisibleAsync();
        await Expect(SellLink(visitor)).ToHaveAttributeAsync("href", "/my-listings");
        await Expect(visitor.GetByTestId("listing-count")).ToHaveCountAsync(0);
        await Expect(visitor.GetByRole(AriaRole.Link, new() { Name = "Visa alla handlare" })).ToHaveCountAsync(0);

        // A, B and C active in that order, and one listing in each of the other statuses.
        var a = await e2e.App.PublishValidAsync(seller, filmstaden, "A-CODE", price: "101");
        await e2e.App.PublishValidAsync(seller, ahlens, "B-CODE", price: "102");
        var c = await e2e.App.PublishValidAsync(seller, filmstaden, "C-CODE", price: "103");
        foreach (var (status, code) in new[] { (ListingStatus.Reserved, "R-CODE"), (ListingStatus.Sold, "S-CODE"), (ListingStatus.Removed, "X-CODE") })
        {
            await e2e.App.SetStatusAsync(await e2e.App.PublishValidAsync(seller, ahlens, code, price: "300"), status);
        }

        await visitor.GotoAsync("/");
        await Expect(visitor.GetByTestId("listing-count")).ToHaveTextAsync("3 annonser · nyaste först");
        var listings = visitor.GetByTestId("listing");
        await Expect(listings.Locator(".price")).ToHaveTextAsync(["103 kr", "102 kr", "101 kr"]);
        await Expect(listings.Locator(".merchant")).ToHaveTextAsync(["Filmstaden", "Åhléns", "Filmstaden"]);
        await Expect(listings.Nth(0)).ToContainTextAsync("Saldo 500 kr");
        await Expect(listings.Nth(0)).ToContainTextAsync("Gäller t.o.m. 2030-12-31");
        await Expect(visitor.GetByTestId("merchant-filter")).ToHaveTextAsync("Alla handlare ▾");

        // The filter: every merchant on the list with its active listings, Alla handlare chosen.
        await visitor.GetByRole(AriaRole.Link, new() { Name = "Filtrera på handlare" }).ClickAsync();
        var sheet = visitor.GetByRole(AriaRole.Dialog, new() { Name = "Filtrera på handlare" });
        await Expect(sheet).ToBeVisibleAsync();
        await Expect(sheet.Locator("label .name")).ToHaveTextAsync(["Alla handlare", "Bio & Bistro", "Filmstaden", "Åhléns"]);
        await Expect(sheet.Locator("label .muted")).ToHaveTextAsync(["3 aktiva annonser", "0 aktiva annonser", "2 aktiva annonser", "1 aktiv annons"]);
        await Expect(sheet.GetByRole(AriaRole.Radio, new() { NameRegex = new Regex("^Alla handlare") })).ToBeCheckedAsync();

        await sheet.GetByRole(AriaRole.Radio, new() { NameRegex = new Regex("^Filmstaden") }).CheckAsync();
        await sheet.GetByRole(AriaRole.Button, new() { Name = "Visa annonser" }).ClickAsync();
        await Expect(visitor).ToHaveURLAsync($"{e2e.Url}/?merchant={filmstaden}");
        await Expect(listings.Locator(".price")).ToHaveTextAsync(["103 kr", "101 kr"]);
        await Expect(listings.Locator(".merchant")).ToHaveTextAsync(["Filmstaden", "Filmstaden"]);
        await Expect(visitor.GetByTestId("merchant-filter")).ToHaveTextAsync("Filmstaden ▾");

        // Closing the filter with ✕ leaves the choice unchanged.
        await visitor.GetByTestId("merchant-filter").ClickAsync();
        await Expect(sheet.GetByRole(AriaRole.Radio, new() { NameRegex = new Regex("^Filmstaden") })).ToBeCheckedAsync();
        await sheet.GetByRole(AriaRole.Radio, new() { NameRegex = new Regex("^Åhléns") }).CheckAsync();
        await sheet.GetByRole(AriaRole.Link, new() { Name = "Stäng" }).ClickAsync();
        await Expect(sheet).ToHaveCountAsync(0);
        await Expect(visitor).ToHaveURLAsync($"{e2e.Url}/?merchant={filmstaden}");
        await Expect(listings).ToHaveCountAsync(2);
        await Expect(visitor.GetByTestId("merchant-filter")).ToHaveTextAsync("Filmstaden ▾");

        // Above 768 px the listings are cards in two columns.
        var desktop = await e2e.NewPageAsync(1280);
        await desktop.GotoAsync("/");
        var cards = desktop.GetByTestId("listing");
        var left = await cards.Nth(0).BoundingBoxAsync();
        var right = await cards.Nth(1).BoundingBoxAsync();
        var below = await cards.Nth(2).BoundingBoxAsync();
        Assert.Equal(left!.Y, right!.Y, 1);
        Assert.True(right.X > left.X + left.Width / 2, "The second card is not beside the first");
        Assert.True(below!.Y > left.Y + left.Height / 2, "The third card is not on a second row");

        // No active listings at Filmstaden.
        await e2e.App.SetStatusAsync(a, ListingStatus.Removed);
        await e2e.App.SetStatusAsync(c, ListingStatus.Removed);
        await visitor.ReloadAsync();
        await Expect(visitor.GetByText("Det finns inga annonser för Filmstaden just nu.")).ToBeVisibleAsync();
        await Expect(SellLink(visitor)).ToBeVisibleAsync();
        await Expect(visitor.GetByTestId("listing-count")).ToHaveCountAsync(0);
        await visitor.GetByRole(AriaRole.Link, new() { Name = "Visa alla handlare" }).ClickAsync();
        await Expect(visitor).ToHaveURLAsync($"{e2e.Url}/");
        await Expect(visitor.GetByTestId("listing-count")).ToHaveTextAsync("1 annons · nyaste först");
    }

    private static ILocator SellLink(IPage page) =>
        page.GetByRole(AriaRole.Link, new() { Name = "Har du ett presentkort du inte vill ha? Sälj det" });
}
