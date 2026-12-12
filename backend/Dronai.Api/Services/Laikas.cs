using System.Globalization;

namespace Dronai.Api.Services;

/// <summary>Datos ir laiko pagalbinės funkcijos (Lietuvos laiko juosta, formatai „yyyy-MM-dd“ ir „HH:mm“).</summary>
public static class Laikas
{
    private static readonly TimeZoneInfo Juosta = RastiJuosta();
    public static readonly CultureInfo Lt = CultureInfo.GetCultureInfo("lt-LT");

    private static TimeZoneInfo RastiJuosta()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Vilnius"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Local; }
    }

    /// <summary>Vietinis laikas (Kind = Unspecified, kad būtų saugomas PostgreSQL „timestamp“ stulpelyje).</summary>
    public static DateTime Dabar => DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Juosta), DateTimeKind.Unspecified);
    public static DateOnly Siandien => DateOnly.FromDateTime(Dabar);
    public static TimeOnly DabartinisLaikas => TimeOnly.FromDateTime(Dabar);

    public static string Tekstu(TimeOnly t) => t.ToString("HH:mm", CultureInfo.InvariantCulture);
    public static string Tekstu(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string Tekstu(DateTime d) => d.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
    public static string? Tekstu(DateOnly? d) => d is DateOnly x ? Tekstu(x) : null;
    public static string Zodziais(DateOnly d) => d.ToString("MMMM d 'd.'", Lt);

    public static bool BandytiData(string? s, out DateOnly d) =>
        DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);

    public static bool BandytiLaika(string? s, out TimeOnly t) =>
        TimeOnly.TryParseExact(s, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out t);

    public static int Minutes(TimeOnly t) => t.Hour * 60 + t.Minute;
    public static TimeOnly IsMinuciu(int m) => new(m / 60, m % 60);

    /// <summary>Lenktynių laikas sekundėmis tekstu: 22.31 → „22,31“, 134.1 → „2:14,10“.</summary>
    public static string Sekundes(double s, bool suMinutemis = false)
    {
        if (!suMinutemis || s < 60) return s.ToString("0.00", Lt);
        var min = (int)(s / 60);
        return $"{min}:{(s - min * 60).ToString("00.00", Lt)}";
    }
}
