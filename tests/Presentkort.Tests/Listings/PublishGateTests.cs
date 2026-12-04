using Microsoft.Extensions.DependencyInjection;
using Presentkort.Accounts;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Listings;

/// <summary>Lägg upp annons requires login and an opened recipient account, on the page and on a direct post.</summary>
public sealed class PublishGateTests(PostgresContainer postgres)
{
    [Fact]
    public async Task RequiresLoginAndOpenedRecipientAccount()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        var merchant = await app.AddMerchantAsync("Stadens Bokhandel");
        (string, string)[] listing =
        [
            ("MerchantId", merchant.ToString()), ("Balance", "500"), ("Price", "420"), ("ValidUntil", "2030-12-31"), ("Code", "QW7R-2K9M-XP4T"),
        ];

        // A logged-out visitor is sent to log in, and back to Lägg upp annons after the login.
        await app.CreateSellerAsync("19900101-1234", "Sara Säljare");
        using var visitor = new WebClient(app);
        await visitor.OpenAsync("/my-listings");
        Assert.Equal("/login", visitor.Url!.AbsolutePath);
        await visitor.PostAsync("/listings/new", "publish", listing);
        Assert.Equal("/login", visitor.Url!.AbsolutePath);
        await visitor.OpenAsync("/listings/new");
        Assert.Equal("/login", visitor.Url!.AbsolutePath);
        Assert.Equal("?returnUrl=%2Flistings%2Fnew", visitor.Url.Query);
        await visitor.SubmitAsync("login");
        await visitor.SubmitAsync("bankid-simulator",
            ("Choice", "new"), ("PersonalIdentityNumber", "19900101-1234"), ("Name", "Sara Säljare"), ("Outcome", "Complete"));
        await visitor.SubmitAsync("create-account", ("Email", "sara@exempel.se"));
        Assert.Equal("/listings/new", visitor.Url!.AbsolutePath);
        Assert.Contains("Stadens Bokhandel", visitor.Text);
        Assert.Equal(0L, await app.CountListingsAsync());

        // Each account without an opened recipient account is sent to the recipient account page, on the page and on a post.
        foreach (var (personalIdentityNumber, name, status) in new[]
        {
            ("19851212-5678", "Karl Saknas", RecipientAccountStatus.None),
            ("19700101-0000", "Anna Ansökt", RecipientAccountStatus.Applied),
            ("19600101-0000", "Nils Nekad", RecipientAccountStatus.Denied),
        })
        {
            var account = await app.CreateAccountAsync(personalIdentityNumber, name);
            await SetRecipientAccountAsync(app, account, status);

            using var browser = new WebClient(app);
            await browser.LogInAsync(personalIdentityNumber, name);
            await browser.OpenAsync("/my-listings");
            Assert.Contains("href=\"/listings/new\"", browser.Html);
            await browser.OpenAsync("/listings/new");
            Assert.Equal("/recipient-account", browser.Url!.AbsolutePath);
            await browser.OpenAsync("/more");
            await browser.PostAsync("/listings/new", "publish", listing);
            Assert.Equal("/recipient-account", browser.Url!.AbsolutePath);
        }

        Assert.Equal(0L, await app.CountListingsAsync());

        // The opened recipient account's post is stored.
        await visitor.SubmitAsync("publish", listing);
        Assert.StartsWith("/my-listings/", visitor.Url!.AbsolutePath);
        Assert.Equal(1L, await app.CountListingsAsync());
    }

    private static async Task SetRecipientAccountAsync(PresentkortApp app, Guid account, RecipientAccountStatus status)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var ct = TestContext.Current.CancellationToken;
        var accounts = scope.ServiceProvider.GetRequiredService<IAccounts>();
        if (status != RecipientAccountStatus.None)
        {
            var reference = "test-" + Guid.NewGuid();
            await accounts.RecordRecipientAccountApplicationAsync(account, reference, ct);
            if (status == RecipientAccountStatus.Denied)
            {
                Assert.True(await accounts.ApplyRecipientAccountOutcomeAsync(reference, RecipientAccountOutcome.Denied, ct));
            }
        }

        Assert.Equal(status, (await accounts.GetRecipientAccountAsync(account, ct)).Status);
    }
}
