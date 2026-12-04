using System.Text.RegularExpressions;
using Presentkort.Listings;
using Presentkort.Tests.TestHost;
using static Microsoft.Playwright.Assertions;

namespace Presentkort.E2E;

/// <summary>The code and the seller's identity show only to the seller, on Min annons.</summary>
public sealed class ListingTests(PostgresContainer postgres, BrowserFixture browser)
{
    private const string Code = "QW7R-2K9M-XP4T";
    private const string SellerName = "Sara Säljare";
    private const string SellerPersonalIdentityNumber = "19900101-1234";

    [Fact]
    public async Task CodeAndSellerVisibleOnlyToSeller()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var merchant = await e2e.App.AddMerchantAsync("Stadens Bokhandel");
        var seller = await e2e.App.CreateSellerAsync(SellerPersonalIdentityNumber, SellerName);
        var listing = await e2e.App.PublishValidAsync(seller, merchant, Code);
        var sold = await e2e.App.PublishValidAsync(seller, merchant, "SOLD-CODE");
        await e2e.App.SetStatusAsync(sold, ListingStatus.Sold);

        var karl = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(karl, "19851212-5678", "Karl Köpare", "karl@exempel.se");
        var visitor = await e2e.NewPageAsync();

        foreach (var page in new[] { karl, visitor })
        {
            await page.GotoAsync("/");
            await Expect(page.GetByTestId("listing")).ToHaveCountAsync(1);
            await HasNoCodeOrSellerAsync(page);

            await page.GetByTestId("listing").ClickAsync();
            await Expect(page).ToHaveURLAsync($"{e2e.Url}/listings/{listing}");
            await Expect(page.GetByText("Koden lämnas ut först när betalningen hålls kvar")).ToBeVisibleAsync();
            await HasNoCodeOrSellerAsync(page);

            // A listing that is not active is not found by others.
            var response = await page.GotoAsync($"/listings/{sold}");
            Assert.Equal(404, response!.Status);
            await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Sidan finns inte" })).ToBeVisibleAsync();
            await HasNoCodeOrSellerAsync(page);
        }

        // Karl is refused Sara's Min annons, and the visitor is sent to log in.
        var refused = await karl.GotoAsync($"/my-listings/{listing}");
        Assert.Equal(404, refused!.Status);
        await Expect(karl.GetByRole(AriaRole.Heading, new() { Name = "Sidan finns inte" })).ToBeVisibleAsync();
        await HasNoCodeOrSellerAsync(karl);
        await visitor.GotoAsync($"/my-listings/{listing}");
        await Expect(visitor).ToHaveURLAsync(new Regex("/login[?]returnUrl="));
        await HasNoCodeOrSellerAsync(visitor);

        // Only Sara's Min annons shows the code.
        var sara = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(sara, SellerPersonalIdentityNumber, SellerName, "sara@exempel.se");
        await sara.GotoAsync($"/my-listings/{listing}");
        await Expect(sara.GetByTestId("code")).ToHaveTextAsync(Code);
    }

    private static async Task HasNoCodeOrSellerAsync(IPage page)
    {
        var html = await page.ContentAsync();
        foreach (var secret in new[] { Code, "QW7R2K9MXP4T", "SOLD-CODE", SellerName, SellerPersonalIdentityNumber })
        {
            Assert.DoesNotContain(secret, html, StringComparison.OrdinalIgnoreCase);
        }
    }
}
