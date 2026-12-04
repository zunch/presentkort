namespace Presentkort.Shared.Configuration;

/// <summary>
/// The environment's time settings, bound from the <c>Settings</c> section as TimeSpan values,
/// for example <c>Settings:ComplaintPeriod=00:10:00</c>.
/// </summary>
public sealed class AppSettings
{
    public const string Section = "Settings";

    /// <summary>The complaint period (N), counted from when the code is handed out.</summary>
    public TimeSpan ComplaintPeriod { get; set; }

    /// <summary>How long before the end of the complaint period the reminder is sent.</summary>
    public TimeSpan ReminderLeadTime { get; set; }

    /// <summary>How long a reservation holds the listing; 15 minutes unless the environment says otherwise.</summary>
    public TimeSpan ReservationTimeout { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>How long the poller waits between its passes; 15 seconds unless the environment says otherwise.</summary>
    public TimeSpan PollerInterval { get; set; } = TimeSpan.FromSeconds(15);
}
