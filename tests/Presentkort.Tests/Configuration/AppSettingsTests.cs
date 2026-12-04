using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Presentkort.Shared.Configuration;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Configuration;

/// <summary>The settings are read from the environment, and the app refuses to start with faulty ones.</summary>
public sealed class AppSettingsTests(PostgresContainer postgres)
{
    [Fact]
    public async Task ReadFromEnvironmentWithDefaultReservationTimeout()
    {
        var connectionString = await postgres.NewDatabaseAsync();

        await using (var app = new PresentkortApp(connectionString))
        {
            var settings = app.Services.GetRequiredService<IOptions<AppSettings>>().Value;
            Assert.Equal(TimeSpan.FromMinutes(10), settings.ComplaintPeriod);
            Assert.Equal(TimeSpan.FromMinutes(2), settings.ReminderLeadTime);
            Assert.Equal(TimeSpan.FromMinutes(15), settings.ReservationTimeout);
        }

        await using (var app = new PresentkortApp(connectionString, new Dictionary<string, string?>
        {
            ["Settings:ComplaintPeriod"] = "3.00:00:00",
            ["Settings:ReminderLeadTime"] = "1.00:00:00",
            ["Settings:ReservationTimeout"] = "00:05:00",
        }))
        {
            var settings = app.Services.GetRequiredService<IOptions<AppSettings>>().Value;
            Assert.Equal(TimeSpan.FromDays(3), settings.ComplaintPeriod);
            Assert.Equal(TimeSpan.FromDays(1), settings.ReminderLeadTime);
            Assert.Equal(TimeSpan.FromMinutes(5), settings.ReservationTimeout);
        }
    }

    public static TheoryData<string, string?, string[]> InvalidSettings => new()
    {
        { "Settings:ReminderLeadTime", "00:10:00", ["Settings:ReminderLeadTime", "must be shorter than Settings:ComplaintPeriod"] },
        { "Settings:ReminderLeadTime", "00:15:00", ["Settings:ReminderLeadTime", "must be shorter than Settings:ComplaintPeriod"] },
        { "Settings:ComplaintPeriod", null, ["Settings:ComplaintPeriod is missing"] },
        { "Settings:ReminderLeadTime", null, ["Settings:ReminderLeadTime is missing"] },
        { "PlatformOwner:Password", null, ["PlatformOwner:Password is missing"] },
        { "ConnectionStrings:Presentkort", null, ["ConnectionStrings:Presentkort is missing"] },
        { "PaymentProviderSimulator:WebhookUrl", null, ["PaymentProviderSimulator:WebhookUrl is missing"] },
        { "PaymentProviderSimulator:WebhookUrl", "/payment-provider/webhook", ["PaymentProviderSimulator:WebhookUrl is missing"] },
        { "Settings:PollerInterval", "00:00:00", ["Settings:PollerInterval must be longer than zero"] },
    };

    [Theory]
    [MemberData(nameof(InvalidSettings))]
    public void RefusesToStartWithInvalidSettings(string key, string? value, string[] message)
    {
        // The database does not exist: reaching it would mean the validation had already let the settings through.
        using var app = new PresentkortApp("Host=127.0.0.1;Port=1;Database=missing;Timeout=1", new Dictionary<string, string?>
        {
            ["Settings:ComplaintPeriod"] = "00:10:00",
            [key] = value,
        });

        var error = Assert.ThrowsAny<OptionsValidationException>(() => app.Services);
        foreach (var part in message)
        {
            Assert.Contains(part, error.Message);
        }
    }
}
