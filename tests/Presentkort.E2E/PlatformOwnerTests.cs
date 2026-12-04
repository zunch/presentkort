using System.Text.RegularExpressions;
using Presentkort.Tests.TestHost;
using static Microsoft.Playwright.Assertions;

namespace Presentkort.E2E;

/// <summary>The platform owner password gives the role for the session, a wrong one does not.</summary>
public sealed class PlatformOwnerTests(PostgresContainer postgres, BrowserFixture browser)
{
    [Fact]
    public async Task CorrectAndWrongPassword()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var page = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(page, "19700101-0000", "Petra Plattform", "petra@exempel.se");

        // Wrong password.
        await OpenPasswordPageAsync(page);
        await page.GetByLabel("Plattformsägarlösenord").FillAsync("wrong-password");
        await page.GetByRole(AriaRole.Button, new() { Name = "Fortsätt som plattformsägare" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Fel lösenord. Du fortsätter som vanligt konto.");
        await Expect(page.GetByLabel("Plattformsägarlösenord")).ToHaveValueAsync("");
        await IsOrdinaryAccountAsync(page, e2e);

        // Correct password.
        await OpenPasswordPageAsync(page);
        await page.GetByLabel("Plattformsägarlösenord").FillAsync(PresentkortApp.PlatformOwnerPassword);
        await page.GetByRole(AriaRole.Button, new() { Name = "Fortsätt som plattformsägare" }).ClickAsync();
        await Expect(page).ToHaveURLAsync($"{e2e.Url}/platform-owner");
        await Expect(page.GetByText("Plattformsägare – aktiv i den här sessionen")).ToBeVisibleAsync();
        await page.GotoAsync("/more");
        await page.GetByRole(AriaRole.Link, new() { Name = "Plattformsägare (aktiv)" }).ClickAsync();
        await Expect(page).ToHaveURLAsync($"{e2e.Url}/platform-owner");
        await Expect(page.GetByText("Plattformsägare – aktiv i den här sessionen")).ToBeVisibleAsync();

        // The role lasts only for the session.
        await LoginSteps.LogOutAsync(page);
        await page.GotoAsync("/login");
        await LoginSteps.IdentifyWithPreviousTestIdentityAsync(page, "Petra Plattform");
        await IsOrdinaryAccountAsync(page, e2e);
    }

    private static async Task OpenPasswordPageAsync(IPage page)
    {
        await page.GotoAsync("/more");
        await page.GetByRole(AriaRole.Link, new() { Name = "Plattformsägare" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/platform-owner/password"));
    }

    private static async Task IsOrdinaryAccountAsync(IPage page, E2EApp e2e)
    {
        await page.GotoAsync("/more");
        await Expect(page.GetByText("Plattformsägare (aktiv)")).ToHaveCountAsync(0);
        await page.GotoAsync("/platform-owner");
        await Expect(page).ToHaveURLAsync(new Regex($"^{e2e.Url}/access-denied([?]|$)"));
        await Expect(page.GetByText("Plattformsägare – aktiv i den här sessionen")).ToHaveCountAsync(0);
    }
}
