using System.Text.RegularExpressions;
using Presentkort.Tests.TestHost;
using static Microsoft.Playwright.Assertions;

namespace Presentkort.E2E;

/// <summary>The platform owner adds a merchant to the merchant list, and a name already on it is refused.</summary>
public sealed class MerchantListTests(PostgresContainer postgres, BrowserFixture browser)
{
    [Fact]
    public async Task PlatformOwnerAddsMerchant()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        await e2e.App.AddMerchantAsync("Åhléns");
        var filmstaden = await e2e.App.AddMerchantAsync("Filmstaden");
        // The platform owner's own account may publish, so that it sees what Lägg upp annons offers.
        var petra = await e2e.App.CreateSellerAsync("19700101-0000", "Petra Plattform");
        await e2e.App.PublishValidAsync(petra, filmstaden, "FILM-1");

        var page = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(page, "19700101-0000", "Petra Plattform", "petra@exempel.se");

        // The password lands on Plattformsägare.
        await page.GotoAsync("/more");
        await page.GetByRole(AriaRole.Link, new() { Name = "Plattformsägare" }).ClickAsync();
        await page.GetByLabel("Plattformsägarlösenord").FillAsync(PresentkortApp.PlatformOwnerPassword);
        await page.GetByRole(AriaRole.Button, new() { Name = "Fortsätt som plattformsägare" }).ClickAsync();
        await Expect(page).ToHaveURLAsync($"{e2e.Url}/platform-owner");
        await Expect(page.GetByText("Plattformsägare – aktiv i den här sessionen")).ToBeVisibleAsync();
        await Expect(page.GetByTestId("merchant-count")).ToHaveTextAsync("2 handlare");

        // Handlarlista: add Clas Ohlson.
        await page.GetByRole(AriaRole.Link, new() { NameRegex = new Regex("^Handlarlista") }).ClickAsync();
        await Expect(page).ToHaveURLAsync($"{e2e.Url}/merchants");
        await Expect(page.GetByLabel("Handlarens namn")).ToHaveAttributeAsync("placeholder", "t.ex. Stadens Bokhandel");
        await Expect(page.GetByText("Lägg bara till handlare vars villkor tillåter vidareförsäljning.")).ToBeVisibleAsync();
        await page.GetByLabel("Handlarens namn").FillAsync("Clas Ohlson");
        await page.GetByRole(AriaRole.Button, new() { Name = "Lägg till" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Handlare (3)" })).ToBeVisibleAsync();
        await IsMerchantListAsync(page);
        await Expect(page.GetByLabel("Handlarens namn")).ToHaveValueAsync("");
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Ta bort" })).ToHaveCountAsync(0);

        // A name already on the list, in another case and with spaces, and an empty name are refused at the field.
        foreach (var (name, error) in new[] { (" åhléns ", "Det finns redan en handlare med det namnet."), ("", "Obligatoriskt") })
        {
            await page.GetByLabel("Handlarens namn").FillAsync(name);
            await page.GetByRole(AriaRole.Button, new() { Name = "Lägg till" }).ClickAsync();
            await Expect(page.GetByTestId("name-error")).ToHaveTextAsync(error);
            await Expect(page.GetByLabel("Handlarens namn")).ToHaveAttributeAsync("aria-invalid", "true");
            await IsMerchantListAsync(page);
        }

        Assert.Equal(1L, await e2e.App.ScalarAsync<long>("SELECT count(*) FROM listings_merchant WHERE lower(\"Name\") = 'åhléns'"));

        // Back to Plattformsägare, and again from Mer's row.
        await page.GetByRole(AriaRole.Link, new() { Name = "Tillbaka" }).ClickAsync();
        await Expect(page).ToHaveURLAsync($"{e2e.Url}/platform-owner");
        await Expect(page.GetByTestId("merchant-count")).ToHaveTextAsync("3 handlare");
        await page.GotoAsync("/more");
        await page.GetByRole(AriaRole.Link, new() { Name = "Plattformsägare (aktiv)" }).ClickAsync();
        await Expect(page).ToHaveURLAsync($"{e2e.Url}/platform-owner");
        await Expect(page.GetByTestId("merchant-count")).ToHaveTextAsync("3 handlare");

        // Clas Ohlson is offered in Lägg upp annons.
        await page.GotoAsync("/listings/new");
        await Expect(page.GetByLabel("Handlare").Locator("option")).ToHaveTextAsync(["Välj handlare", "Clas Ohlson", "Filmstaden", "Åhléns"]);
    }

    private static async Task IsMerchantListAsync(IPage page)
    {
        var rows = page.GetByTestId("merchant");
        await Expect(rows.Locator(".name")).ToHaveTextAsync(["Clas Ohlson", "Filmstaden", "Åhléns"]);
        await Expect(rows.Locator(".muted")).ToHaveTextAsync(["0 aktiva annonser", "1 aktiv annons", "0 aktiva annonser"]);
    }
}
