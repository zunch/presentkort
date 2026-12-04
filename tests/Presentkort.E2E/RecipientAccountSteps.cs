using System.Text.RegularExpressions;
using static Microsoft.Playwright.Assertions;

namespace Presentkort.E2E;

/// <summary>The seller's steps from the recipient account page through the payment provider simulator.</summary>
public static class RecipientAccountSteps
{
    public const string BankAccount = "8327-9, 123 456 789-0";

    /// <summary>Long enough for the poller (every second in the suite) and the page's own reload (every two seconds).</summary>
    public static readonly LocatorAssertionsToBeVisibleOptions AfterMessage = new() { Timeout = 15_000 };

    /// <summary>From the recipient account page to the simulator with the apply button the page shows.</summary>
    public static async Task ToSimulatorAsync(IPage page, string button = "Ansök hos betalleverantören")
    {
        await page.GotoAsync("/recipient-account");
        await page.GetByRole(AriaRole.Button, new() { Name = button }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/simulator/payment-provider/recipient-account[?]application="));
    }

    /// <summary>Enters the bank account and chooses an outcome, which returns to the recipient account page.</summary>
    public static async Task ChooseOutcomeAsync(IPage page, string outcome)
    {
        if (outcome != "Avbryt ansökan")
        {
            await page.GetByLabel("Bankkonto (clearingnummer och kontonummer)").FillAsync(BankAccount);
        }

        await page.GetByRole(AriaRole.Button, new() { Name = outcome, Exact = true }).ClickAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/recipient-account$"));
    }

    public static async Task MoreShowsStatusAsync(IPage page, string status)
    {
        await page.GotoAsync("/more");
        await Expect(page.GetByTestId("recipient-account-status")).ToHaveTextAsync(status);
    }
}
