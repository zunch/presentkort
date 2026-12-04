using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Accounts;
using Presentkort.Tests.TestHost;
using static Microsoft.Playwright.Assertions;

namespace Presentkort.E2E;

/// <summary>Scenarios S01–S05: login with the BankID simulator, the create-account page and the return address.</summary>
public sealed class LoginTests(PostgresContainer postgres, BrowserFixture browser)
{
    private const string PersonalIdentityNumber = "19900101-1234";
    private const string Name = "Sara Säljare";

    [Fact]
    public async Task FirstLoginCreatesAccountAndRequiresEmail()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var page = await e2e.NewPageAsync();
        Assert.Equal(0, await e2e.App.CountAccountsAsync(PersonalIdentityNumber));

        await page.GotoAsync("/login");
        await LoginSteps.IdentifyWithNewTestIdentityAsync(page, PersonalIdentityNumber, Name);

        await Expect(page).ToHaveURLAsync(new Regex("/create-account"));
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Från BankID" })).ToBeVisibleAsync();
        await Expect(page.GetByTestId("bankid-name")).ToHaveTextAsync(Name);
        await Expect(page.GetByTestId("bankid-personal-identity-number")).ToHaveTextAsync(PersonalIdentityNumber);

        await LoginSteps.EnterEmailAsync(page, "sara@exempel.se");
        await Expect(page).ToHaveURLAsync($"{e2e.Url}/");

        Assert.Equal(1, await e2e.App.CountAccountsAsync(PersonalIdentityNumber));
        var id = await e2e.App.AccountIdAsync(PersonalIdentityNumber);
        await using (var scope = e2e.App.Services.CreateAsyncScope())
        {
            var account = await scope.ServiceProvider.GetRequiredService<IAccounts>()
                .GetAccountDetailsAsync(id!.Value, TestContext.Current.CancellationToken);
            Assert.Equal(new AccountDetails(id.Value, Name, "sara@exempel.se"), account);
        }

        await page.GotoAsync("/more");
        await Expect(page.GetByTestId("profile-name")).ToHaveTextAsync(Name);
        await Expect(page.GetByTestId("profile-email")).ToHaveTextAsync("sara@exempel.se");
        await Expect(page.Locator("main")).Not.ToContainTextAsync(PersonalIdentityNumber);
    }

    [Fact]
    public async Task ReturningLoginReachesSameAccount()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var page = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(page, PersonalIdentityNumber, Name, "sara@exempel.se");
        await LoginSteps.LogOutAsync(page);

        await page.GotoAsync("/login");
        await LoginSteps.ToSimulatorAsync(page);
        await Expect(page.GetByText("Tidigare använda testidentiteter")).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Radio, new() { Name = Name }).CheckAsync();
        await LoginSteps.ChooseOutcomeAsync(page, "Lyckas");

        await Expect(page).ToHaveURLAsync($"{e2e.Url}/");
        await page.GotoAsync("/more");
        await Expect(page.GetByTestId("profile-email")).ToHaveTextAsync("sara@exempel.se");
        Assert.Equal(1, await e2e.App.CountAccountsAsync(PersonalIdentityNumber));

        var otherBrowser = await e2e.NewPageAsync();
        await otherBrowser.GotoAsync("/login");
        await LoginSteps.ToSimulatorAsync(otherBrowser);
        await Expect(otherBrowser.GetByText("Tidigare använda testidentiteter")).Not.ToBeVisibleAsync();
        await Expect(otherBrowser.Locator("body")).Not.ToContainTextAsync(PersonalIdentityNumber);
        await Expect(otherBrowser.Locator("body")).Not.ToContainTextAsync(Name);
    }

    [Fact]
    public async Task CancelledAndFailedLogin()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var page = await e2e.NewPageAsync();
        await page.GotoAsync("/login");

        foreach (var outcome in new[] { "Avbryts", "Misslyckas" })
        {
            await LoginSteps.ToSimulatorAsync(page);
            await page.GetByLabel("Personnummer").FillAsync(PersonalIdentityNumber);
            await page.GetByLabel("Namn").FillAsync(Name);
            await LoginSteps.ChooseOutcomeAsync(page, outcome);

            await Expect(page).ToHaveURLAsync(new Regex("/login[?]failed=1"));
            await Expect(page.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Inloggningen genomfördes inte.");
            await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Försök igen" })).ToBeVisibleAsync();
        }

        Assert.Equal(0, await e2e.App.ScalarAsync<long>("SELECT count(*) FROM accounts_account"));
        await page.GotoAsync("/more");
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Logga in med BankID" })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Logga ut" })).Not.ToBeVisibleAsync();
    }

    [Fact]
    public async Task InvalidEmailAndAccountWithoutEmail()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var page = await e2e.NewPageAsync();
        await page.GotoAsync("/login");
        await LoginSteps.IdentifyWithNewTestIdentityAsync(page, PersonalIdentityNumber, Name);

        await LoginSteps.EnterEmailAsync(page, "sara@");
        await Expect(page).ToHaveURLAsync(new Regex("/create-account"));
        await Expect(page.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Ange en giltig e-postadress, till exempel namn@exempel.se.");
        await Expect(page.GetByLabel("E-postadress")).ToHaveAttributeAsync("aria-invalid", "true");
        Assert.Null(await EmailAsync(e2e));

        await page.GotoAsync("/more");
        await Expect(page).ToHaveURLAsync(new Regex("/create-account[?]returnUrl=%2Fmore"));

        await page.GotoAsync("/login");
        await LoginSteps.IdentifyWithPreviousTestIdentityAsync(page, Name);
        await Expect(page).ToHaveURLAsync(new Regex("/create-account"));
        await page.GotoAsync("/");
        await Expect(page).ToHaveURLAsync(new Regex("/create-account"));

        Assert.Null(await EmailAsync(e2e));
        Assert.Equal(1, await e2e.App.CountAccountsAsync(PersonalIdentityNumber));
    }

    [Fact]
    public async Task ReturnsWhereLoginStarted()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var page = await e2e.NewPageAsync();

        // First login, from a page that requires login.
        await page.GotoAsync("/platform-owner/password");
        await Expect(page).ToHaveURLAsync(new Regex("/login[?]returnUrl=%2Fplatform-owner%2Fpassword"));
        await LoginSteps.IdentifyWithNewTestIdentityAsync(page, PersonalIdentityNumber, Name);
        await LoginSteps.EnterEmailAsync(page, "sara@exempel.se");
        await Expect(page).ToHaveURLAsync($"{e2e.Url}/platform-owner/password");

        // A later login with a return address inside the app.
        await LoginSteps.LogOutAsync(page);
        await page.GotoAsync("/login?returnUrl=%2Fmore");
        await LoginSteps.IdentifyWithPreviousTestIdentityAsync(page, Name);
        await Expect(page).ToHaveURLAsync($"{e2e.Url}/more");

        // A return address outside the app, or none, leads to the start page.
        foreach (var loginPage in new[] { "/login?returnUrl=https%3A%2F%2Fexample.com%2F", "/login?returnUrl=%2F%2Fexample.com", "/login" })
        {
            await LoginSteps.LogOutAsync(page);
            await page.GotoAsync(loginPage);
            await LoginSteps.IdentifyWithPreviousTestIdentityAsync(page, Name);
            await Expect(page).ToHaveURLAsync($"{e2e.Url}/");
        }
    }

    private static Task<string?> EmailAsync(E2EApp e2e) =>
        e2e.App.ScalarAsync<string?>("SELECT \"Email\" FROM accounts_account WHERE \"PersonalIdentityNumber\" = @p", PersonalIdentityNumber);
}
