using System.Text.RegularExpressions;
using Presentkort.Tests.TestHost;
using static Microsoft.Playwright.Assertions;

namespace Presentkort.E2E;

/// <summary>Scenario S12: the more page logged in and logged out, and logging out.</summary>
public sealed class MoreTests(PostgresContainer postgres, BrowserFixture browser)
{
    [Fact]
    public async Task MoreLoggedInLoggedOutAndLogout()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);

        var visitor = await e2e.NewPageAsync();
        await visitor.GotoAsync("/more");
        await IsLoggedOutAsync(visitor);

        var page = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(page, "19900101-1234", "Sara Säljare", "sara@exempel.se");
        await page.GotoAsync("/more");
        await Expect(page.GetByTestId("profile-name")).ToHaveTextAsync("Sara Säljare");
        await Expect(page.GetByTestId("profile-email")).ToHaveTextAsync("sara@exempel.se");
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Plattformsägare" })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Om testläget" })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Logga ut" })).ToBeVisibleAsync();
        await Expect(page.Locator("body")).Not.ToContainTextAsync("19900101-1234");

        await page.GetByRole(AriaRole.Button, new() { Name = "Logga ut" }).ClickAsync();
        await IsLoggedOutAsync(page);
        var cookies = await page.Context.CookiesAsync();
        Assert.DoesNotContain(cookies, c => c.Name == "presentkort.session");

        await page.GotoAsync("/platform-owner/password");
        await Expect(page).ToHaveURLAsync(new Regex("/login"));
    }

    private static async Task IsLoggedOutAsync(IPage page)
    {
        await Expect(page).ToHaveURLAsync(new Regex("/more$"));
        var content = page.Locator("main");
        await Expect(content.GetByRole(AriaRole.Link)).ToHaveCountAsync(1);
        await Expect(content.GetByRole(AriaRole.Link, new() { Name = "Logga in med BankID" })).ToBeVisibleAsync();
        await Expect(content.GetByTestId("profile-name")).ToHaveCountAsync(0);
        await Expect(content.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
    }
}
