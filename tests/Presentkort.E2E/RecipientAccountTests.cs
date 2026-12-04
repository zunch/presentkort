using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Accounts;
using Presentkort.Tests.TestHost;
using static Microsoft.Playwright.Assertions;
using static Presentkort.E2E.RecipientAccountSteps;

namespace Presentkort.E2E;

/// <summary>The seller applies for a recipient account in the payment provider simulator and sees its status.</summary>
public sealed class RecipientAccountTests(PostgresContainer postgres, BrowserFixture browser)
{
    private const string PersonalIdentityNumber = "19900101-1234";
    private const string Name = "Sara Säljare";

    [Fact]
    public async Task ApplicationOpenedAllTheWay()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var page = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(page, PersonalIdentityNumber, Name, "sara@exempel.se");
        var account = (await e2e.App.AccountIdAsync(PersonalIdentityNumber))!.Value;

        await page.GotoAsync("/more");
        await page.GetByRole(AriaRole.Link, new() { NameRegex = new Regex("^Mottagarkonto") }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/recipient-account$"));
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Skaffa ett mottagarkonto" })).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Ansök hos betalleverantören" }).ClickAsync();

        await Expect(page.Locator("header.simbar")).ToHaveTextAsync("Simulator: Betalleverantör");
        await Expect(page.GetByTestId("applicant")).ToHaveTextAsync("Sökande: Sara Säljare");

        // The webhook is unreachable for a while, so the page shows the application in progress until the message arrives.
        e2e.App.Webhook.Failure = HttpStatusCode.ServiceUnavailable;
        await ChooseOutcomeAsync(page, "Öppnat");
        await Expect(page.GetByText("Ansökan pågår")).ToBeVisibleAsync();
        await Expect(page.GetByText("Betalleverantören behandlar din ansökan.")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Ansök") })).ToHaveCountAsync(0);

        e2e.App.Webhook.Failure = null;
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Mottagarkontot är öppnat" })).ToBeVisibleAsync(AfterMessage);
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Lägg upp annons" })).ToBeVisibleAsync();
        Assert.Contains(e2e.App.Webhook.Calls, call => call.Status == HttpStatusCode.OK);

        await MoreShowsStatusAsync(page, "Öppnat");
        await using (var scope = e2e.App.Services.CreateAsyncScope())
        {
            Assert.True(await scope.ServiceProvider.GetRequiredService<IAccounts>().MayPublishAsync(account, TestContext.Current.CancellationToken));
        }

        await page.GetByRole(AriaRole.Link, new() { Name = "Simulator: besked från betalleverantören" }).ClickAsync();
        var message = page.GetByTestId("message");
        await Expect(message).ToHaveCountAsync(1);
        await Expect(message.Locator("td.type")).ToHaveTextAsync("Mottagarkonto öppnat");
        await Expect(message.GetByTestId("status")).ToHaveTextAsync("Levererat");

        await page.GotoAsync("/recipient-account");
        await page.GetByRole(AriaRole.Link, new() { Name = "Lägg upp annons" }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/listings/new$"));
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Lägg upp annons" })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task PendingApplicationOffersNoNewApplication()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var page = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(page, PersonalIdentityNumber, Name, "sara@exempel.se");
        var account = (await e2e.App.AccountIdAsync(PersonalIdentityNumber))!.Value;

        // The seller leaves the simulator without choosing: the application stays applied.
        await ToSimulatorAsync(page);
        var simulatorUrl = page.Url;
        await page.GotoAsync("/recipient-account");

        await Expect(page.GetByText("Ansökan pågår")).ToBeVisibleAsync();
        await Expect(page.GetByText("Betalleverantören behandlar din ansökan.")).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Ansök") })).ToHaveCountAsync(0);
        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Fortsätt hos betalleverantören" })).ToHaveAttributeAsync("href", new Regex(Regex.Escape(new Uri(simulatorUrl).PathAndQuery) + "$"));

        await page.GotoAsync("/listings/new");
        await Expect(page).ToHaveURLAsync(new Regex("/recipient-account$"));

        await MoreShowsStatusAsync(page, "Väntar");
        await using var scope = e2e.App.Services.CreateAsyncScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<IAccounts>().MayPublishAsync(account, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DeniedAndApplyAgain()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var page = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(page, PersonalIdentityNumber, Name, "sara@exempel.se");
        var account = (await e2e.App.AccountIdAsync(PersonalIdentityNumber))!.Value;

        await ToSimulatorAsync(page);
        await ChooseOutcomeAsync(page, "Nekat");
        await Expect(page.GetByText("Betalleverantören nekade mottagarkontot.")).ToBeVisibleAsync(AfterMessage);
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Ansök igen" })).ToBeVisibleAsync();
        await MoreShowsStatusAsync(page, "Nekat");
        await using (var scope = e2e.App.Services.CreateAsyncScope())
        {
            Assert.False(await scope.ServiceProvider.GetRequiredService<IAccounts>().MayPublishAsync(account, TestContext.Current.CancellationToken));
        }

        await ToSimulatorAsync(page, "Ansök igen");
        await ChooseOutcomeAsync(page, "Öppnat");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Mottagarkontot är öppnat" })).ToBeVisibleAsync(AfterMessage);
        await MoreShowsStatusAsync(page, "Öppnat");
    }

    [Fact]
    public async Task CancelledApplicationLeavesNoRecipientAccount()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var page = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(page, PersonalIdentityNumber, Name, "sara@exempel.se");
        var account = (await e2e.App.AccountIdAsync(PersonalIdentityNumber))!.Value;

        await ToSimulatorAsync(page);
        await ChooseOutcomeAsync(page, "Avbryt ansökan");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Skaffa ett mottagarkonto" })).ToBeVisibleAsync(AfterMessage);
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Ansök hos betalleverantören" })).ToBeVisibleAsync();
        await MoreShowsStatusAsync(page, "Ej öppnat");

        await using var scope = e2e.App.Services.CreateAsyncScope();
        var recipientAccount = await scope.ServiceProvider.GetRequiredService<IAccounts>().GetRecipientAccountAsync(account, TestContext.Current.CancellationToken);
        Assert.Equal(RecipientAccountStatus.None, recipientAccount.Status);
        Assert.Equal("Cancelled", await e2e.App.ScalarAsync<string>("SELECT \"Status\" FROM accounts_recipient_account_application"));
    }

    [Fact]
    public async Task PublishRequiresLoginAndRecipientAccount()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);
        var page = await e2e.NewPageAsync();

        // First login, entering through the recipient account page.
        await page.GotoAsync("/recipient-account");
        await Expect(page).ToHaveURLAsync(new Regex("/login[?]returnUrl=%2Frecipient-account$"));
        await LoginSteps.IdentifyWithNewTestIdentityAsync(page, PersonalIdentityNumber, Name);
        await LoginSteps.EnterEmailAsync(page, "sara@exempel.se");
        await Expect(page).ToHaveURLAsync($"{e2e.Url}/recipient-account");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Skaffa ett mottagarkonto" })).ToBeVisibleAsync();

        // A later login, entering through the publish address: the gate sends the account without a recipient account on.
        await LoginSteps.LogOutAsync(page);
        await page.GotoAsync("/listings/new");
        await Expect(page).ToHaveURLAsync(new Regex("/login[?]returnUrl=%2Flistings%2Fnew$"));
        await LoginSteps.IdentifyWithPreviousTestIdentityAsync(page, Name);
        await Expect(page).ToHaveURLAsync($"{e2e.Url}/recipient-account");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Skaffa ett mottagarkonto" })).ToBeVisibleAsync();
    }
}
