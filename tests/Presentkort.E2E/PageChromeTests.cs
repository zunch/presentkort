using Presentkort.Tests.TestHost;
using static Microsoft.Playwright.Assertions;

namespace Presentkort.E2E;

/// <summary>Scenario S09: the test mode banner and the navigation on every page this story builds.</summary>
public sealed class PageChromeTests(PostgresContainer postgres, BrowserFixture browser)
{
    private const string Banner = "Testläge – inga riktiga pengar. Mejl hamnar i Inkorg. Använd påhittade uppgifter.";
    private static readonly string[] Tabs = ["Annonser", "Mina köp", "Sälj", "Inkorg", "Mer"];

    [Theory]
    [InlineData(360)]
    [InlineData(1280)]
    public async Task TestModeShownOnEveryPage(int width)
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);

        var loggedOut = await e2e.NewPageAsync(width);
        foreach (var url in new[] { "/", "/login", "/login?failed=1", "/more", "/access-denied", "/page-that-does-not-exist" })
        {
            await loggedOut.GotoAsync(url);
            await HasAppChromeAsync(loggedOut, width);
        }

        foreach (var url in new[] { "/login", "/login?failed=1" })
        {
            await loggedOut.GotoAsync(url);
            await Expect(loggedOut.Locator("main")).ToContainTextAsync("Använd påhittade personnummer och namn.");
        }

        await loggedOut.GotoAsync("/login");
        await LoginSteps.ToSimulatorAsync(loggedOut);
        await HasSimulatorChromeAsync(loggedOut);

        var loggedIn = await e2e.NewPageAsync(width);
        await loggedIn.GotoAsync("/login");
        await LoginSteps.IdentifyWithNewTestIdentityAsync(loggedIn, "19900101-1234", "Sara Säljare");
        await HasAppChromeAsync(loggedIn, width); // The create-account page
        await LoginSteps.EnterEmailAsync(loggedIn, "sara@exempel.se");
        foreach (var url in new[] { "/", "/more", "/platform-owner/password", "/access-denied" })
        {
            await loggedIn.GotoAsync(url);
            await HasAppChromeAsync(loggedIn, width);
        }
    }

    private static async Task HasAppChromeAsync(IPage page, int width)
    {
        var appbar = page.Locator("header.appbar");
        var banner = page.Locator(".test-mode-banner");
        await Expect(banner).ToHaveTextAsync(Banner);
        await IsDirectlyBelowAsync(banner, appbar);

        var bottom = page.Locator("nav.bottomnav");
        var horizontal = page.Locator("header nav.topnav");
        var visible = width <= 768 ? bottom : horizontal;
        var hidden = width <= 768 ? horizontal : bottom;
        await Expect(visible).ToBeVisibleAsync();
        await Expect(hidden).ToBeHiddenAsync();
        await Expect(visible.GetByRole(AriaRole.Link)).ToHaveTextAsync(Tabs);

        if (width > 768)
        {
            var content = await page.Locator("main").BoundingBoxAsync();
            Assert.True(content!.Width <= 720, $"The content is {content.Width} px wide on {page.Url}");
        }
    }

    private static async Task HasSimulatorChromeAsync(IPage page)
    {
        var header = page.Locator("header.simbar");
        await Expect(header).ToHaveTextAsync("Simulator: BankID");
        await Expect(page.Locator("header.appbar")).ToHaveCountAsync(0);
        await Expect(page.Locator("nav")).ToHaveCountAsync(0);
        var banner = page.Locator(".test-mode-banner");
        await Expect(banner).ToHaveTextAsync(Banner);
        await IsDirectlyBelowAsync(banner, header);
        await Expect(page.Locator("main")).ToContainTextAsync("Använd påhittade personnummer och namn.");
    }

    private static async Task IsDirectlyBelowAsync(ILocator below, ILocator above)
    {
        var a = await above.BoundingBoxAsync();
        var b = await below.BoundingBoxAsync();
        Assert.InRange(b!.Y - (a!.Y + a.Height), -1, 1);
    }
}
