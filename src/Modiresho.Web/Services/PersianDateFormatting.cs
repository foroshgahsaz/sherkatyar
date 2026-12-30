using System.Globalization;
using System.Text;

namespace Modiresho.Web.Services;

public static class PersianDateFormatting
{
    private static readonly PersianCalendar Calendar = new();

    public static string TodayShamsi() => Format(DateTime.Now);

    public static string Format(DateTime dateTime)
    {
        var y = Calendar.GetYear(dateTime);
        var m = Calendar.GetMonth(dateTime);
        var d = Calendar.GetDayOfMonth(dateTime);
        return Format(y, m, d);
    }

    public static string Format(int year, int month, int day) =>
        ToPersianDigits($"{year:0000}/{month:00}/{day:00}");

    public static (int Year, int Month, int Day)? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var normalized = ToWesternDigits(text.Trim());
        var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 3
            || !int.TryParse(parts[0], out var y)
            || !int.TryParse(parts[1], out var m)
            || !int.TryParse(parts[2], out var d))
        {
            return null;
        }

        if (y < 1300 || y > 1500 || m is < 1 or > 12)
        {
            return null;
        }

        var maxDay = Calendar.GetDaysInMonth(y, m);
        if (d < 1 || d > maxDay)
        {
            return null;
        }

        return (y, m, d);
    }

    public static DateTime ToGregorian(int year, int month, int day) =>
        Calendar.ToDateTime(year, month, day, 0, 0, 0, 0);

    public static int GetDaysInMonth(int year, int month) => Calendar.GetDaysInMonth(year, month);

    public static (int Year, int Month) GetMonthContaining(DateTime date) =>
        (Calendar.GetYear(date), Calendar.GetMonth(date));

    public static string[] MonthNames =>
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند",
    ];

    public static string ToPersianDigits(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            sb.Append(ch switch
            {
                '0' => '۰',
                '1' => '۱',
                '2' => '۲',
                '3' => '۳',
                '4' => '۴',
                '5' => '۵',
                '6' => '۶',
                '7' => '۷',
                '8' => '۸',
                '9' => '۹',
                _ => ch,
            });
        }

        return sb.ToString();
    }

    public static string ToWesternDigits(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var sb = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            sb.Append(ch switch
            {
                '۰' => '0',
                '۱' => '1',
                '۲' => '2',
                '۳' => '3',
                '۴' => '4',
                '۵' => '5',
                '۶' => '6',
                '۷' => '7',
                '۸' => '8',
                '۹' => '9',
                _ => ch,
            });
        }

        return sb.ToString();
    }
}