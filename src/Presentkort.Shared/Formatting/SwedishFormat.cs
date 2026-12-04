using System.Globalization;

namespace Presentkort.Shared.Formatting;

/// <summary>
/// How the app shows amounts, dates and durations: in SEK and in Swedish time, which is used only for display and for
/// the end of a validity date (UTC is stored).
/// </summary>
public static class SwedishFormat
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("sv-SE");

    /// <summary>Europe/Stockholm, with its changes between winter and summer time.</summary>
    public static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

    /// <summary>Compares names in Swedish alphabetical order (Å, Ä, Ö after Z), ignoring case.</summary>
    public static readonly StringComparer NameOrder = StringComparer.Create(Culture, CompareOptions.IgnoreCase);

    /// <summary>A whole amount of kronor, such as "1 000 kr".</summary>
    public static string Kronor(int amount) => amount.ToString("N0", Culture) + " kr";

    public static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>The date in Swedish time of a moment stored in UTC.</summary>
    public static string Date(DateTimeOffset moment) =>
        TimeZoneInfo.ConvertTime(moment, Zone).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>The date and time in Swedish time of a moment stored in UTC, such as "2026-12-01 14:30".</summary>
    public static string DateTime(DateTimeOffset moment) =>
        TimeZoneInfo.ConvertTime(moment, Zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>The end of the day in Swedish time, which is the start of the next day there, as a moment in UTC.</summary>
    public static DateTimeOffset EndOfDay(DateOnly date)
    {
        if (date == DateOnly.MaxValue)
        {
            // No next day to start: the last representable date never ends.
            return DateTimeOffset.MaxValue;
        }

        var nextDay = date.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(nextDay, Zone), TimeSpan.Zero);
    }

    /// <summary>
    /// A duration in the largest whole unit that fits, such as "7 dagar", "2 timmar", "10 minuter" or "5 sekunder".
    /// Used for the settings' periods, such as the complaint period and the reservation timeout.
    /// </summary>
    public static string Duration(TimeSpan duration)
    {
        (double Value, string One, string Many)[] units =
        [
            (duration.TotalDays, "dag", "dagar"),
            (duration.TotalHours, "timme", "timmar"),
            (duration.TotalMinutes, "minut", "minuter"),
        ];
        foreach (var (value, one, many) in units)
        {
            if (value >= 1 && value == Math.Floor(value))
            {
                return Count((long)value, one, many);
            }
        }

        var seconds = (long)Math.Floor(duration.TotalSeconds);
        return Count(seconds, "sekund", "sekunder");
    }

    /// <summary>A count with the singular or plural word, such as "1 aktiv annons" or "3 aktiva annonser".</summary>
    public static string Count(long count, string one, string many) => $"{count} {(count == 1 ? one : many)}";
}
