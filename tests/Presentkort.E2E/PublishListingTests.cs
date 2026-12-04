using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Presentkort.Shared.Formatting;
using Presentkort.Tests.TestHost;
using static Microsoft.Playwright.Assertions;
using static Presentkort.E2E.RecipientAccountSteps;

namespace Presentkort.E2E;

/// <summary>The seller publishes a listing that everyone sees without its code, and invalid fields are refused at the field.</summary>
public sealed class PublishListingTests(PostgresContainer postgres, BrowserFixture browser)
{
    private const string Code = "QW7R-2K9M-XP4T";
    private const string PersonalIdentityNumber = "19900101-1234";
    private const string Name = "Sara Säljare";

    private static readonly Dictionary<string, string?> SevenDays = new()
    {
        ["Settings:ComplaintPeriod"] = "7.00:00:00",
        ["Settings:ReminderLeadTime"] = "1.00:00:00",
    };

    [Fact]
    public async Task SellerPublishesAndListingVisibleToAll()
    {
        // The day the scenario is set, so that its validity date stays far enough ahead.
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 10, 0, 0, TimeSpan.Zero));
        await using var e2e = await E2EApp.StartAsync(postgres, browser, SevenDays, s => s.AddSingleton<TimeProvider>(clock));
        await e2e.App.AddMerchantAsync("Stadens Bokhandel");

        // Sara opens her recipient account in the payment provider simulator.
        var sara = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(sara, PersonalIdentityNumber, Name, "sara@exempel.se");
        await ToSimulatorAsync(sara);
        await ChooseOutcomeAsync(sara, "Öppnat");
        await Expect(sara.GetByRole(AriaRole.Heading, new() { Name = "Mottagarkontot är öppnat" })).ToBeVisibleAsync(AfterMessage);

        // Sälj, then Lägg upp annons.
        await sara.Locator("nav.bottomnav").GetByRole(AriaRole.Link, new() { Name = "Sälj" }).ClickAsync();
        await Expect(sara).ToHaveURLAsync($"{e2e.Url}/my-listings");
        await sara.GetByRole(AriaRole.Link, new() { Name = "Lägg upp annons" }).ClickAsync();
        await Expect(sara).ToHaveURLAsync($"{e2e.Url}/listings/new");
        await Expect(sara.GetByText("Kortet måste gälla minst hela reklamationstiden (7 dagar)")).ToBeVisibleAsync();
        await sara.GetByLabel("Handlare").SelectOptionAsync(new SelectOptionValue { Label = "Stadens Bokhandel" });
        await sara.GetByLabel("Saldo (kr)").FillAsync("500");
        await sara.GetByLabel("Pris (kr)").FillAsync("420");
        await sara.GetByLabel("Giltighetsdatum").FillAsync("2027-03-31");
        await sara.GetByLabel("Kod").FillAsync(Code);
        await sara.GetByRole(AriaRole.Button, new() { Name = "Lägg upp" }).ClickAsync();

        // Min annons shows the listing with its code.
        await Expect(sara).ToHaveURLAsync(new Regex("/my-listings/[0-9a-f-]{36}$"));
        await Expect(sara.GetByTestId("status")).ToHaveTextAsync("Aktiv");
        await Expect(sara.GetByTestId("merchant")).ToHaveTextAsync("Stadens Bokhandel");
        await Expect(sara.GetByTestId("price")).ToHaveTextAsync("420 kr");
        await Expect(sara.GetByTestId("balance")).ToHaveTextAsync("500 kr");
        await Expect(sara.GetByTestId("valid-until")).ToHaveTextAsync("2027-03-31");
        await Expect(sara.GetByTestId("code")).ToHaveTextAsync(Code);
        Assert.Equal(1L, await e2e.App.CountListingsAsync());

        // A logged-out visitor sees the listing first, and opens it.
        var visitor = await e2e.NewPageAsync();
        await visitor.GotoAsync("/");
        var first = visitor.GetByTestId("listing").First;
        await Expect(first.Locator(".price")).ToHaveTextAsync("420 kr");
        await Expect(first).ToContainTextAsync("Saldo 500 kr");
        await Expect(first).ToContainTextAsync("Stadens Bokhandel");
        await Expect(first).ToContainTextAsync("Gäller t.o.m. 2027-03-31");
        await HasNoCodeOrSellerAsync(visitor);

        await first.ClickAsync();
        await Expect(visitor).ToHaveURLAsync(new Regex("/listings/[0-9a-f-]{36}$"));
        await Expect(visitor.GetByTestId("merchant")).ToHaveTextAsync("Stadens Bokhandel");
        await Expect(visitor.GetByTestId("price")).ToHaveTextAsync("420 kr");
        await Expect(visitor.GetByTestId("balance")).ToHaveTextAsync("500 kr");
        await Expect(visitor.GetByTestId("valid-until")).ToHaveTextAsync("2027-03-31");
        await Expect(visitor.GetByText("Koden lämnas ut först när betalningen hålls kvar")).ToBeVisibleAsync();
        await HasNoCodeOrSellerAsync(visitor);
    }

    [Fact]
    public async Task InvalidFieldsRefusedWithReason()
    {
        await using var e2e = await E2EApp.StartAsync(postgres, browser, SevenDays);
        var merchant = await e2e.App.AddMerchantAsync("Stadens Bokhandel");
        await e2e.App.CreateSellerAsync(PersonalIdentityNumber, Name);
        var page = await e2e.NewPageAsync();
        await LoginSteps.CreateAccountAsync(page, PersonalIdentityNumber, Name, "sara@exempel.se");
        await page.GotoAsync("/listings/new");

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, SwedishFormat.Zone).Date);
        var valid = SwedishFormat.Date(today.AddDays(30));
        var priceRule = "Priset ska vara större än 0 och högst lika med saldot (500 kr).";

        // No merchant chosen and an empty code.
        await FillAsync(page, merchant: null, "500", "420", valid, "");
        await RefusedAsync(page, ("MerchantId", "Obligatoriskt"), ("Code", "Obligatoriskt"));
        await Expect(page.GetByLabel("Saldo (kr)")).ToHaveValueAsync("500");
        await Expect(page.GetByLabel("Pris (kr)")).ToHaveValueAsync("420");
        await Expect(page.GetByLabel("Giltighetsdatum")).ToHaveValueAsync(valid);

        foreach (var (balance, price, validUntil, field, error) in new[]
        {
            ("0", "420", valid, "Balance", "Saldot ska vara större än 0."),
            ("500", "600", valid, "Price", priceRule),
            ("500", "0", valid, "Price", priceRule),
            ("500", "420", SwedishFormat.Date(today.AddDays(2)), "ValidUntil", "Kortet måste gälla minst hela reklamationstiden."),
        })
        {
            await FillAsync(page, "Stadens Bokhandel", balance, price, validUntil, Code);
            await RefusedAsync(page, (field, error));
            await Expect(page.GetByLabel("Handlare")).ToHaveValueAsync(merchant.ToString());
            await Expect(page.GetByLabel("Saldo (kr)")).ToHaveValueAsync(balance);
            await Expect(page.GetByLabel("Pris (kr)")).ToHaveValueAsync(price);
            await Expect(page.GetByLabel("Giltighetsdatum")).ToHaveValueAsync(validUntil);
            await Expect(page.GetByLabel("Kod")).ToHaveValueAsync(Code);
        }

        // A merchant id that is not on the merchant list, posted by changing the form outside the page's choices.
        await FillAsync(page, "Stadens Bokhandel", "500", "420", valid, Code);
        await page.Locator("#merchant option:checked").EvaluateAsync($"option => option.value = '{Guid.NewGuid()}'");
        await RefusedAsync(page, ("MerchantId", "Obligatoriskt"));

        Assert.Equal(0L, await e2e.App.CountListingsAsync());
    }

    private static async Task FillAsync(IPage page, string? merchant, string balance, string price, string validUntil, string code)
    {
        await page.GetByLabel("Handlare").SelectOptionAsync(new SelectOptionValue { Label = merchant ?? "Välj handlare" });
        await page.GetByLabel("Saldo (kr)").FillAsync(balance);
        await page.GetByLabel("Pris (kr)").FillAsync(price);
        await page.GetByLabel("Giltighetsdatum").FillAsync(validUntil);
        await page.GetByLabel("Kod").FillAsync(code);
    }

    /// <summary>Lägg upp is refused with exactly these reasons, each at its field, and the page stays.</summary>
    private static async Task RefusedAsync(IPage page, params (string Field, string Error)[] errors)
    {
        await page.GetByRole(AriaRole.Button, new() { Name = "Lägg upp" }).ClickAsync();
        foreach (var (field, error) in errors)
        {
            await Expect(page.GetByTestId($"{field}-error")).ToHaveTextAsync(error);
        }

        await Expect(page.Locator(".error")).ToHaveCountAsync(errors.Length);
        await Expect(page).ToHaveURLAsync(new Regex("/listings/new$"));
    }

    private static async Task HasNoCodeOrSellerAsync(IPage page)
    {
        var html = await page.ContentAsync();
        foreach (var secret in new[] { Code, "QW7R2K9MXP4T", Name, PersonalIdentityNumber })
        {
            Assert.DoesNotContain(secret, html, StringComparison.OrdinalIgnoreCase);
        }
    }
}
