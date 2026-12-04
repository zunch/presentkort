using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Accounts;

/// <summary>The email gate lets an account through once its email address is saved, also when another browser saved it.</summary>
public sealed class EmailGateTests(PostgresContainer postgres)
{
    [Fact]
    public async Task EmailSavedInAnotherBrowserOpensTheApp()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());

        using var first = new WebClient(app);
        await first.OpenAsync("/login");
        await first.SubmitAsync("login");
        await first.SubmitAsync("bankid-simulator",
            ("Choice", "new"), ("PersonalIdentityNumber", "19900101-1234"), ("Name", "Sara Säljare"), ("Outcome", "Complete"));
        Assert.Equal("/create-account", first.Url!.AbsolutePath);

        using var second = new WebClient(app);
        await second.LogInAsync("19900101-1234", "Sara Säljare", "sara@exempel.se");

        await first.OpenAsync("/more");
        Assert.Equal("/more", first.Url!.AbsolutePath);
        Assert.Contains("sara@exempel.se", first.Text);
    }
}
