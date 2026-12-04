using System.Text.RegularExpressions;

namespace Presentkort.E2E;

/// <summary>The tester's steps through the login page, the BankID simulator and the create-account page.</summary>
public static class LoginSteps
{
    /// <summary>From the login page to the simulator, with a new test identity and the successful outcome.</summary>
    public static async Task IdentifyWithNewTestIdentityAsync(IPage page, string personalIdentityNumber, string name)
    {
        await ToSimulatorAsync(page);
        var newIdentity = page.GetByRole(AriaRole.Radio, new() { Name = "Ny testidentitet" });
        if (await newIdentity.CountAsync() > 0)
        {
            await newIdentity.CheckAsync();
        }

        await page.GetByLabel("Personnummer").FillAsync(personalIdentityNumber);
        await page.GetByLabel("Namn").FillAsync(name);
        await ChooseOutcomeAsync(page, "Lyckas");
    }

    /// <summary>From the login page to the simulator, with a previously used test identity and the successful outcome.</summary>
    public static async Task IdentifyWithPreviousTestIdentityAsync(IPage page, string name)
    {
        await ToSimulatorAsync(page);
        await page.GetByRole(AriaRole.Radio, new() { Name = name }).CheckAsync();
        await ChooseOutcomeAsync(page, "Lyckas");
    }

    /// <summary>The whole first login: a new test identity and an email address on the create-account page.</summary>
    public static async Task CreateAccountAsync(IPage page, string personalIdentityNumber, string name, string email)
    {
        await page.GotoAsync("/login");
        await IdentifyWithNewTestIdentityAsync(page, personalIdentityNumber, name);
        await EnterEmailAsync(page, email);
    }

    public static async Task EnterEmailAsync(IPage page, string email)
    {
        await Assertions.Expect(page).ToHaveURLAsync(new Regex("/create-account"));
        await page.GetByLabel("E-postadress").FillAsync(email);
        await page.GetByRole(AriaRole.Button, new() { Name = "Fortsätt" }).ClickAsync();
    }

    public static async Task ToSimulatorAsync(IPage page)
    {
        var button = page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^(Logga in med BankID|Försök igen)$") });
        await button.ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(new Regex("/simulator/bankid[?]order="));
    }

    public static async Task ChooseOutcomeAsync(IPage page, string outcome) =>
        await page.GetByRole(AriaRole.Button, new() { Name = outcome, Exact = true }).ClickAsync();

    public static async Task LogOutAsync(IPage page)
    {
        await page.GotoAsync("/more");
        await page.GetByRole(AriaRole.Button, new() { Name = "Logga ut" }).ClickAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Link, new() { Name = "Logga in med BankID" })).ToBeVisibleAsync();
    }
}
