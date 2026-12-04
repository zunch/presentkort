using System.Net;
using System.Text.RegularExpressions;
using Presentkort.Tests.TestHost;
using static Microsoft.Playwright.Assertions;
using static Presentkort.E2E.RecipientAccountSteps;

namespace Presentkort.E2E;

/// <summary>The payment provider simulator's list of messages to the platform, its filters and Skicka igen.</summary>
public sealed class MessageListTests(PostgresContainer postgres, BrowserFixture browser)
{
    [Fact]
    public async Task ListFilterAndSendAgain()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser);

        // Sara's opened message is delivered; Karl's denied message stays queued while the webhook is unreachable.
        var sara = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(sara, "19900101-1234", "Sara Säljare", "sara@exempel.se");
        await ToSimulatorAsync(sara);
        await ChooseOutcomeAsync(sara, "Öppnat");
        await Expect(sara.GetByRole(AriaRole.Heading, new() { Name = "Mottagarkontot är öppnat" })).ToBeVisibleAsync(AfterMessage);

        var karl = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(karl, "19851212-5678", "Karl Köpare", "karl@exempel.se");
        e2e.App.Webhook.Failure = HttpStatusCode.ServiceUnavailable;
        await ToSimulatorAsync(karl);
        await ChooseOutcomeAsync(karl, "Nekat");

        await karl.GotoAsync("/more");
        await karl.GetByRole(AriaRole.Link, new() { Name = "Simulator: besked från betalleverantören" }).ClickAsync();
        await Expect(karl.Locator("header.simbar")).ToHaveTextAsync("Simulator: Betalleverantör");
        await Expect(karl.GetByRole(AriaRole.Heading, new() { Name = "Besked till plattformen" })).ToBeVisibleAsync();

        var messages = karl.GetByTestId("message");
        await Expect(messages.Locator("td.type")).ToHaveTextAsync(["Mottagarkonto nekat", "Mottagarkonto öppnat"]);
        await Expect(messages.GetByTestId("status")).ToHaveTextAsync(["Köat", "Levererat"]);
        await Expect(messages.GetByTestId("delivery-count")).ToHaveTextAsync(["0 gånger", "1 gång"]);
        await Expect(messages.Locator("td").Nth(2)).ToHaveTextAsync(new Regex(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$"));
        await Expect(messages.GetByRole(AriaRole.Button, new() { Name = "Skicka igen" })).ToHaveCountAsync(2);

        // Filters: no payment messages yet, both recipient account messages, then all again.
        await karl.GetByRole(AriaRole.Link, new() { Name = "Betalning", Exact = true }).ClickAsync();
        await Expect(karl).ToHaveURLAsync(new Regex("[?]filter=Payment$"));
        await Expect(messages).ToHaveCountAsync(0);
        await Expect(karl.GetByText("Inga besked.")).ToBeVisibleAsync();
        await karl.GetByRole(AriaRole.Link, new() { Name = "Mottagarkonto", Exact = true }).ClickAsync();
        await Expect(messages.Locator("td.type")).ToHaveTextAsync(["Mottagarkonto nekat", "Mottagarkonto öppnat"]);
        await Expect(karl.GetByRole(AriaRole.Link, new() { Name = "Mottagarkonto", Exact = true })).ToHaveAttributeAsync("aria-current", "page");
        await karl.GetByRole(AriaRole.Link, new() { Name = "Alla", Exact = true }).ClickAsync();
        await Expect(messages).ToHaveCountAsync(2);

        // Skicka igen on Sara's delivered message queues it again; once the webhook answers, it is sent once more and
        // changes nothing at the platform.
        var opened = messages.Filter(new() { HasText = "Mottagarkonto öppnat" });
        await opened.GetByRole(AriaRole.Button, new() { Name = "Skicka igen" }).ClickAsync();
        await Expect(opened.GetByTestId("status")).ToHaveTextAsync("Köat");
        await Expect(opened.GetByTestId("delivery-count")).ToHaveTextAsync("1 gång");
        e2e.App.Webhook.Failure = null;
        await ReloadUntilAsync(karl, opened.GetByTestId("delivery-count"), "2 gånger");
        await Expect(opened.GetByTestId("status")).ToHaveTextAsync("Levererat");
        // Karl's queued message may be delivered just after the reload that showed Sara's, so reload until it is too.
        await ReloadUntilAsync(karl, messages.Filter(new() { HasText = "Mottagarkonto nekat" }).GetByTestId("status"), "Levererat");

        await MoreShowsStatusAsync(sara, "Öppnat");
        Assert.Equal(1L, await e2e.App.ScalarAsync<long>(
            "SELECT count(*) FROM accounts_recipient_account_application WHERE \"Status\" = 'Opened'"));
        Assert.Equal(2L, await e2e.App.ScalarAsync<long>("SELECT count(*) FROM payment_provider_processed_message"));

        await karl.GetByRole(AriaRole.Link, new() { Name = "← Tillbaka till appen" }).ClickAsync();
        await Expect(karl).ToHaveURLAsync($"{e2e.Url}/more");
    }

    /// <summary>The list does not reload itself; the tester reloads it until the next delivery has happened.</summary>
    private static async Task ReloadUntilAsync(IPage page, ILocator locator, string text)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (await locator.TextContentAsync() != text)
        {
            Assert.True(DateTime.UtcNow < deadline, $"Not '{text}' within 15 seconds");
            await page.WaitForTimeoutAsync(250);
            await page.ReloadAsync();
        }
    }
}
