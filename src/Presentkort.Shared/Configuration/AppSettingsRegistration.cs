using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Presentkort.Shared.Configuration;

public static class AppSettingsRegistration
{
    /// <summary>
    /// Binds <see cref="AppSettings"/> from the environment and validates them when the app starts, so that the
    /// app refuses to start with missing or contradictory values.
    /// </summary>
    public static IServiceCollection AddAppSettings(this IServiceCollection services)
    {
        services.AddOptions<AppSettings>()
            .BindConfiguration(AppSettings.Section)
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<AppSettings>, AppSettingsValidation>();
        return services;
    }
}

internal sealed class AppSettingsValidation(IConfiguration configuration) : IValidateOptions<AppSettings>
{
    private const string ComplaintPeriod = AppSettings.Section + ":" + nameof(AppSettings.ComplaintPeriod);
    private const string ReminderLeadTime = AppSettings.Section + ":" + nameof(AppSettings.ReminderLeadTime);
    private const string ReservationTimeout = AppSettings.Section + ":" + nameof(AppSettings.ReservationTimeout);
    private const string PollerInterval = AppSettings.Section + ":" + nameof(AppSettings.PollerInterval);

    public ValidateOptionsResult Validate(string? name, AppSettings options)
    {
        var failures = new List<string>();

        RequirePositive(ComplaintPeriod, options.ComplaintPeriod, required: true, failures);
        RequirePositive(ReminderLeadTime, options.ReminderLeadTime, required: true, failures);
        RequirePositive(ReservationTimeout, options.ReservationTimeout, required: false, failures);
        RequirePositive(PollerInterval, options.PollerInterval, required: false, failures);

        if (failures.Count == 0 && options.ReminderLeadTime >= options.ComplaintPeriod)
        {
            failures.Add($"{ReminderLeadTime} ({options.ReminderLeadTime}) must be shorter than {ComplaintPeriod} ({options.ComplaintPeriod}).");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private void RequirePositive(string key, TimeSpan value, bool required, List<string> failures)
    {
        if (required && string.IsNullOrWhiteSpace(configuration[key]))
        {
            failures.Add($"{key} is missing from the environment's settings.");
        }
        else if (value <= TimeSpan.Zero)
        {
            failures.Add($"{key} must be longer than zero.");
        }
    }
}
