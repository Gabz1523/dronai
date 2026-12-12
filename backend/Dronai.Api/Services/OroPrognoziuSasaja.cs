using System.Globalization;
using System.Text.Json;

namespace Dronai.Api.Services;

/// <summary>Prognozė lenktynių vietai ir laikui.</summary>
public record OroPrognoze(double Temperatura, double VejoGreitis, double Krituliai, string Saltinis);

public class OroPaslaugaNepasiekiama(string message) : Exception(message);

/// <summary>
/// «boundary» Oro prognozių sąsaja – sąsaja su išorine sistema „Oro prognozių paslauga“ (Open-Meteo API, be rakto).
/// Demonstracijai be interneto galima įjungti imitaciją: appsettings.json „OroPrognozes:Imitacija“ = true,
/// tada prognozė imama iš „OroPrognozes:ImitacijosDuomenys“ pagal trasos miestą.
/// </summary>
public class OroPrognoziuSasaja(HttpClient http, IConfiguration config)
{
    public double LeistinasVejoGreitis => config.GetValue("OroPrognozes:LeistinasVejoGreitis", 8.0);
    public double LeistiniKrituliai => config.GetValue("OroPrognozes:LeistiniKrituliai", 2.0);

    /// <summary>5–6. Užklausti orų prognozės (trasos vieta, lenktynių data) → Grąžinti prognozę.</summary>
    public async Task<OroPrognoze> UzklaustiPrognozesAsync(string trasosVieta, DateOnly data, TimeOnly laikas)
    {
        var miestas = trasosVieta.Split(',')[0].Trim();
        if (config.GetValue("OroPrognozes:Imitacija", false))
        {
            var s = config.GetSection($"OroPrognozes:ImitacijosDuomenys:{miestas}");
            if (!s.Exists()) s = config.GetSection("OroPrognozes:ImitacijosDuomenys:Kita");
            return new OroPrognoze(s.GetValue("Temperatura", 5.0), s.GetValue("VejoGreitis", 3.0), s.GetValue("Krituliai", 0.0), "imitacija");
        }

        try
        {
            using var geo = JsonDocument.Parse(await http.GetStringAsync(
                $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(miestas)}&count=1&language=lt&format=json"));
            if (!geo.RootElement.TryGetProperty("results", out var rez) || rez.GetArrayLength() == 0)
                throw new OroPaslaugaNepasiekiama($"Oro prognozių paslauga nerado vietovės „{miestas}“");
            var lat = rez[0].GetProperty("latitude").GetDouble().ToString(CultureInfo.InvariantCulture);
            var lon = rez[0].GetProperty("longitude").GetDouble().ToString(CultureInfo.InvariantCulture);
            var d = Laikas.Tekstu(data);
            using var prog = JsonDocument.Parse(await http.GetStringAsync(
                $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}&hourly=temperature_2m,precipitation,wind_speed_10m" +
                $"&wind_speed_unit=ms&timezone=Europe%2FVilnius&start_date={d}&end_date={d}"));
            var hourly = prog.RootElement.GetProperty("hourly");
            var i = Math.Clamp(laikas.Hour, 0, hourly.GetProperty("time").GetArrayLength() - 1);
            return new OroPrognoze(
                hourly.GetProperty("temperature_2m")[i].GetDouble(),
                hourly.GetProperty("wind_speed_10m")[i].GetDouble(),
                hourly.GetProperty("precipitation")[i].GetDouble(),
                "Open-Meteo");
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new OroPaslaugaNepasiekiama("Oro prognozių paslauga nepasiekiama. Bandykite vėliau.");
        }
    }
}
