using UnityEngine;

public static class OperatingCalendar
{
    public const int DaysPerWeek = 7;

    public const int OpeningHour = 5;
    public const int ClosingHour = 22;

    public const int OperatingMinutesPerDay = (ClosingHour - OpeningHour) * 60;

    // private const int ClockStepMinutes = 30;

    private static readonly string[] WeekdayNames =
    {
        "MON",
        "TUES",
        "WED",
        "THURS",
        "FRI",
        "SAT",
        "SUN"
    };

    // dayOfWeek uses Monday = 1 through Sunday = 7.
    public static string GetWeekdayName(int dayOfWeek)
    {
        int index = (dayOfWeek - 1) % DaysPerWeek;

        if (index < 0)
            index += DaysPerWeek;

        return WeekdayNames[index];
    }

    public static bool IsWeekend(int dayOfWeek)
    {
        return dayOfWeek == 6 || dayOfWeek == 7;
    }

    // Holiday days are absolute campaign operating days:
    // Week 1 Monday = 1, Week 1 Tuesday = 2, and so on.
    public static bool IsHoliday(int absoluteOperatingDay, int[] holidayOperatingDays)
    {
        if (holidayOperatingDays == null || absoluteOperatingDay <= 0)
            return false;

        for (int i = 0; i < holidayOperatingDays.Length; i++)
        {
            if (holidayOperatingDays[i] == absoluteOperatingDay)
                return true;
        }

        return false;
    }

    // dayProgress is 0 at 5:00 AM and 1 at 10:00 PM.
    public static string FormatClockTime(float dayProgress, float simulationSpeed)
    {
        int clockStepMinutes = 10;
        if (simulationSpeed <= 1f)
            clockStepMinutes = 5;
        else if (simulationSpeed <= 3f)
            clockStepMinutes = 10;
        else if (simulationSpeed <= 5f)
            clockStepMinutes = 30;

        dayProgress = Mathf.Clamp01(dayProgress);

        int elapsedMinutes = Mathf.FloorToInt(dayProgress * OperatingMinutesPerDay);

        elapsedMinutes = (elapsedMinutes / clockStepMinutes) * clockStepMinutes;

        int totalMinutes = OpeningHour * 60 + elapsedMinutes;

        if (dayProgress >= 1f)
            totalMinutes = ClosingHour * 60;

        int hour24 = totalMinutes / 60;
        int minute = totalMinutes % 60;

        int hour12 = hour24 % 12;

        if (hour12 == 0)
            hour12 = 12;

        string period = hour24 < 12 ? "AM" : "PM";

        return $"{hour12}:{minute:00} {period}";
    }
}
