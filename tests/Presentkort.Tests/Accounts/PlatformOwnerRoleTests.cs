using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Accounts;

/// <summary>Scenario S08: the platform owner role cannot be reached with only an identity in the BankID simulator.</summary>
public sealed class PlatformOwnerRoleTests(PostgresContainer postgres)
{
    [Fact]
    public async Task RoleCannotBeReachedWithBankIdAlone()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());

        (string PersonalIdentityNumber, string Name)[] identities =
        [
            ("19900101-1234", "Sara Säljare"),
            ("19851212-5678", "Karl Köpare"),
            ("19700101-0000", "Plattformsägare"),
        ];
        foreach (var (personalIdentityNumber, name) in identities)
        {
            using var browser = new WebClient(app);
            await browser.LogInAsync(personalIdentityNumber, name);
            await browser.OpenAsync("/more");
            Assert.Contains(name, browser.Text);

            await browser.OpenAsync(PresentkortApp.PlatformOwnerTestPage);
            Assert.Equal("/access-denied", browser.Url!.AbsolutePath);
            Assert.DoesNotContain("Plattformsägarens testsida", browser.Text);
        }

        using var loggedOut = new WebClient(app);
        await loggedOut.OpenAsync("/platform-owner/password");
        Assert.Equal("/login", loggedOut.Url!.AbsolutePath);
        Assert.Equal("?returnUrl=%2Fplatform-owner%2Fpassword", loggedOut.Url.Query);

        await loggedOut.OpenAsync(PresentkortApp.PlatformOwnerTestPage);
        Assert.Equal("/login", loggedOut.Url!.AbsolutePath);
    }
}
